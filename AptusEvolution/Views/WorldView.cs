 //   AptusEvolution - An Evolution Simulation
 //   Copyright(C) 2020 - Brendan Price 
 //
 //   This program is free software: you can redistribute it and/or modify
 //   it under the terms of the GNU General Public License as published by
 //   the Free Software Foundation, either version 3 of the License, or
 //   (at your option) any later version.
 //
 //   This program is distributed in the hope that it will be useful,
 //   but WITHOUT ANY WARRANTY; without even the implied warranty of
 //   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 //   GNU General Public License for more details.
 //
 //   You should have received a copy of the GNU General Public License
 //   along with this program. If not, see<https://www.gnu.org/licenses/>.

using Evolution.Replicator;
using Evolution.World;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Evolution
{
    /// <summary>
    /// The world, drawn as water with light falling into it. The mouse wheel zooms, dragging moves, and a click picks an organism to follow.
    ///
    /// Everything shown is true: the water is as bright as the light that really reaches it, and every cell can be made out once zoomed in.
    /// </summary>
    public class WorldView : FrameworkElement
    {
        private const double LARGEST_SCALE = 40;            //on screen, for each cell
        private const double SCALE_TO_FOLLOW = 18;
        private const double SMALLEST_DETAILED_SCALE = 5;   //in pixels. Below this, each cell is only a dot
        private const double ZOOM_EACH_NOTCH = 1.25;
        private const double MOST_SKY = 40;
        private const double SKY_WHEN_ZOOMED = 30;
        private const double BED_WHEN_ZOOMED = 70;
        private const int BED_ROWS = 90;
        private const int GROUND_DETAIL = 4;                //pixels for each square
        private const int MOST_GROUND_PIXELS = 6_000_000;   //so that very large worlds have less detail
        private const int MOST_PIXELS_ACROSS = 2560;        //so that very large screens do not slow it down
        private const double VIEW_SPEED = 9;                //how quickly the view and the bodies catch up with where they should be
        private const double BODY_SPEED = 14;
        private const double LIGHT_SPEED = 3;
        private const int MOST_STEPS_TO_SMOOTH = 5;         //if more have passed, as in fast forward, bodies just jump
        private const double FURTHEST_TO_SMOOTH = 5;        //squares
        private const double CLICK_REACH = 9;
        private const double DRAG_STARTS = 4;
        private const double TAIL_BEATS = 0.35;             //pictures of its wave, each step
        private const double PLUME_SWAYS = 0.12;            //likewise
        private const int GLOW = 0xFF8436;                  //of warm water
        private const double STEPS_TO_DRIFT = 100;          //for a newborn to leave its parent
        private const double BUD_SIZE = 0.3;                //to begin with, next to its full size
        private const double LETS_GO = 0.38;                //when the thread to its parent breaks, as a share of that time
        private const int THREAD = 0xC9C7A8;

        private static readonly Brush s_sky = Gradient(0x2A7F8C, 0xA9E4E2);
        private static readonly Brush s_deep = Colours.BrushOf(0x0B0F12);

        private readonly PictureExchange m_noPictures = new PictureExchange();
        private readonly SpriteStore m_sprites = new SpriteStore();
        private readonly Painter m_painter = new Painter();
        private WorldPicture m_picture;
        private WriteableBitmap m_layer;        //everything that lives, over the water
        private WriteableBitmap m_water;
        private BitmapSource m_ground;    //rock, and what is below the world
        private Terrain m_terrain;
        private Terrain m_noWorld;      //null if there is a world

        private int[] m_waterPixels = new int[0];
        private float[] m_light = new float[0];     //what reaches each square, from 0 to 1, catching up with what it is now
        private byte[] m_leaves = new byte[0];
        private float[] m_warmth = new float[0];    //likewise
        private byte[] m_gills = new byte[0];
        private int m_columns = 1;                  //of water
        private int m_rows = 1;

        //The view. Inverse is squares for each unit of screen, and Left and Top are the place in the world at its corner
        private readonly record struct View(double Inverse, double Left, double Top);
        private View m_view = new View(1, 1, 1);
        private View m_target = new View(1, 1, 1);
        private bool m_isWhole = true;
        private bool m_isFollowing;

        private sealed class Shown
        {
            public double X, Y, Angle;
            public double DriftX, DriftY;       //a newborn is drawn this far from where it really is, as it drifts there from its parent
            public double Size = 1;
            public double Birth = 1;            //from 0, when it buds, to 1, when it is where it should be
            public Shown Parent;                //null once it has drifted away
            public double BudX, BudY;           //the part of its parent that it grew from, as in the genetic code
            public Point Bud;                   //where that is in the world
            public Sprite Sprite;
            public long Frame;
        }
        private readonly Dictionary<Organism, Shown> m_shown = new Dictionary<Organism, Shown>();
        private long m_frame;
        private long m_lastStep;
        private bool m_isMoving;        //something has still to catch up
        private bool m_isStale = true;  //must be drawn again, even if nothing has happened
        private readonly Stopwatch m_clock = Stopwatch.StartNew();
        private double m_lastTime;

        private Point m_pressedAt;
        private Point m_draggedTo;
        private bool m_isPressed;
        private bool m_isDragging;

        /// <summary>
        /// Where the pictures of the world come from
        /// </summary>
        public PictureExchange Pictures { get; set; }

        /// <summary>
        /// The organism that was clicked, or null. It may have died since.
        /// </summary>
        public Organism Selected { get; private set; }
        public event Action SelectionChanged;

        //As they were in the newest picture
        public bool IsSelectedAlive { get; private set; }
        public ulong SelectedGrown { get; private set; }
        public int SelectedCellCount { get; private set; }

        public int FramesDrawn { get; private set; }
        public double MillisecondsToDraw { get; private set; }  //on average, lately

        public double Scale
        {
            get
            {
                return 1 / m_view.Inverse;
            }
        }

        public bool IsWhole
        {
            get
            {
                return m_isWhole;
            }
        }

        public WorldView()
        {
            Focusable = true;
            ClipToBounds = true;
            FocusVisualStyle = null;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.Linear); //so that the water is smooth
            Loaded += (sender, e) =>
            {
                CompositionTarget.Rendering -= NextFrame;
                CompositionTarget.Rendering += NextFrame;
            };
            Unloaded += (sender, e) => CompositionTarget.Rendering -= NextFrame;
            SizeChanged += (sender, e) => m_isStale = true;
        }

        /// <summary>
        /// Call this when the window closes
        /// </summary>
        public void Close()
        {
            CompositionTarget.Rendering -= NextFrame;
            m_sprites.Close();
        }

        private static Brush Gradient(int top, int bottom)
        {
            LinearGradientBrush brush = new LinearGradientBrush(((SolidColorBrush)Colours.BrushOf(top)).Color, ((SolidColorBrush)Colours.BrushOf(bottom)).Color, 90);
            brush.Freeze();
            return brush;
        }

        private void NextFrame(object sender, EventArgs e)
        {
            double now = m_clock.Elapsed.TotalSeconds;
            double passed = Math.Min(0.1, now - m_lastTime);
            m_lastTime = now;
            if (!IsVisible || ActualWidth < 1 || ActualHeight < 1)
            {
                return;
            }
            bool isNew = (Pictures ?? m_noPictures).TryTake(ref m_picture);
            if (!isNew && !m_isStale && !m_isMoving)
            {
                return;
            }
            Draw(passed, isNew);
            FramesDrawn++;
            MillisecondsToDraw += ((m_clock.Elapsed.TotalSeconds - now) * 1000 - MillisecondsToDraw) * 0.1;
        }

        private void Draw(double passed, bool isNew)
        {
            m_frame++;
            m_isStale = false;
            m_isMoving = false;
            bool isWorld = m_picture?.Width > 0;
            if (isNew && !isWorld)
            {
                m_shown.Clear();
                Select(null);
                m_light = new float[0];
            }
            long step = isWorld ? m_picture.Step : 0;
            bool isJump = step < m_lastStep || step - m_lastStep > MOST_STEPS_TO_SMOOTH;
            bool isLongJump = step < m_lastStep || step - m_lastStep > STEPS_TO_DRIFT / 2; //a shorter one, as when the computer is busy, should not cut a birth short
            m_lastStep = step;

            SetTerrain(isWorld);
            MoveBodies(isJump ? 1 : 1 - Math.Exp(-passed * BODY_SPEED), isLongJump);
            MoveView(1 - Math.Exp(-passed * VIEW_SPEED));
            ShineLight(isJump ? 1 : 1 - Math.Exp(-passed * LIGHT_SPEED));
            PaintLife();
            InvalidateVisual();
            if (m_frame % 300 == 0)
            {
                foreach (Organism gone in m_shown.Where(pair => m_frame - pair.Value.Frame > 1).Select(pair => pair.Key).ToList())
                {
                    m_shown.Remove(gone);
                }
            }
        }

        private static int DefaultSize(int size)
        {
            return Math.Clamp(size - 2 * Convert.ToInt32(System.Configuration.ConfigurationManager.AppSettings["PetriDishBorderThickness"]), 20, 10000);
        }

        private void SetTerrain(bool isWorld)
        {
            int width = isWorld ? m_picture.Width : DefaultSize(World.Environment.WorldWidth);
            int height = isWorld ? m_picture.Height : DefaultSize(World.Environment.WorldHeight);
            if (isWorld ? m_terrain == m_picture.Terrain : m_noWorld != null && m_terrain == m_noWorld && m_noWorld.Width == width && m_noWorld.Height == height)
            {
                return;
            }
            m_noWorld = isWorld ? null : new Terrain(width, height, false, 0); //open water, until a world begins
            m_terrain = isWorld ? m_picture.Terrain : m_noWorld;
            //Organisms can be in rows and columns from 1 to one less than these
            m_columns = width - 1;
            m_rows = height - 1;
            m_water = new WriteableBitmap(m_columns, m_rows, 96, 96, PixelFormats.Bgr32, null);
            m_waterPixels = new int[m_columns * m_rows];
            m_leaves = new byte[m_columns * m_rows];
            m_gills = new byte[m_columns * m_rows];
            m_light = new float[0];
            m_ground = MakeGround(m_terrain);
            m_isWhole = true;
            m_view = m_target = WholeView();
        }

        //------------------------------------------------------------ light and water

        /// <summary>
        /// Work out how much light reaches every square, just as the world does. Each leaf takes its share of what the leaves above it left.
        /// </summary>
        private void ShineLight(double share)
        {
            bool isFirst = m_light.Length != m_waterPixels.Length;
            if (isFirst)
            {
                m_light = new float[m_waterPixels.Length];
                m_warmth = new float[m_waterPixels.Length];
                share = 1;
            }
            Array.Clear(m_leaves, 0, m_leaves.Length);
            Array.Clear(m_gills, 0, m_gills.Length);
            if (m_picture != null)
            {
                foreach (WorldPicture.CellShape cell in m_picture.Cells)
                {
                    if (cell.Type == CellType.Leaf)
                    {
                        m_leaves[(cell.Y - 1) * m_columns + cell.X - 1]++;
                    }
                    else if (cell.Type == CellType.Gill)
                    {
                        m_gills[(cell.Y - 1) * m_columns + cell.X - 1]++;
                    }
                }
            }
            float[] reaching = new float[m_columns];
            float[] smooth = new float[m_columns];
            Array.Fill(reaching, 1);
            float leftByLeaf = (float)(1 - Rules.LeafShare);
            float change = (float)share;
            bool isChanging = false;
            for (int y = 0; y < m_rows; y++)
            {
                for (int x = 0; x < m_columns; x++)
                {
                    if (!m_terrain.IsLit(x + 1, y + 1))
                    {
                        reaching[x] = 0;
                    }
                }
                float here = (float)(Rules.LightAt(y + 1) / Rules.LightAt(0));
                int row = y * m_columns;
                for (int x = 0; x < m_columns; x++)
                {
                    for (int leaves = m_leaves[row + x]; leaves > 0; leaves--)
                    {
                        reaching[x] *= leftByLeaf;
                    }
                }
                //Blur it slightly from side to side, as light does in water
                for (int x = 0; x < m_columns; x++)
                {
                    int left = Math.Max(0, x - 1), right = Math.Min(m_columns - 1, x + 1);
                    smooth[x] = (reaching[Math.Max(0, x - 2)] + 2 * reaching[left] + 3 * reaching[x] + 2 * reaching[right] + reaching[Math.Min(m_columns - 1, x + 2)]) / 9;
                }
                for (int x = 0; x < m_columns; x++)
                {
                    float gap = here * smooth[x] - m_light[row + x];
                    isChanging |= MathF.Abs(gap) > 0.01f;
                    m_light[row + x] += gap * change;
                    m_waterPixels[row + x] = s_waterColours[(int)(Math.Clamp(m_light[row + x], 0, 1) * (s_waterColours.Length - 1))];
                }
            }
            if (m_terrain.HasVents)
            {
                isChanging |= WarmWater(change);
            }
            m_isMoving |= isChanging;
            m_water.WritePixels(new Int32Rect(0, 0, m_columns, m_rows), m_waterPixels, m_columns * 4, 0);
        }

        /// <summary>
        /// Make the water glow where it is warm, going up from the floor. Each gill takes its share of what the gills below it left.
        /// Returns whether it is still changing.
        /// </summary>
        private bool WarmWater(float share)
        {
            const double SHIMMER = 0.35;
            const double STRONGEST = 0.8;
            float[] reaching = new float[m_columns];
            Array.Fill(reaching, 1);
            float leftByGill = (float)(1 - Rules.GillShare);
            double risen = (m_picture?.Step ?? 0) * 0.07;   //so that it shimmers upwards, and is still when the world is
            bool isChanging = false;
            for (int y = m_rows - 1; y >= 0; y--)
            {
                int row = y * m_columns;
                for (int x = 0; x < m_columns; x++)
                {
                    for (int gills = m_gills[row + x]; gills > 0; gills--)
                    {
                        reaching[x] *= leftByGill;
                    }
                }
                for (int x = 0; x < m_columns; x++)
                {
                    double warmth = m_terrain.WarmthAt(x + 1, y + 1);
                    if (warmth == 0)
                    {
                        continue;
                    }
                    float smooth = (reaching[Math.Max(0, x - 1)] + 2 * reaching[x] + reaching[Math.Min(m_columns - 1, x + 1)]) / 4;
                    float gap = (float)warmth * smooth - m_warmth[row + x];
                    isChanging |= MathF.Abs(gap) > 0.01f;
                    m_warmth[row + x] += gap * share;
                    if (m_warmth[row + x] > 0.01f)
                    {
                        double shimmer = 1 + SHIMMER * (Noise(x / 2.5, (y + risen) / 7) * 2 - 1);
                        m_waterPixels[row + x] = Mix(m_waterPixels[row + x], GLOW, Math.Clamp(m_warmth[row + x] * shimmer, 0, 1) * STRONGEST);
                    }
                }
            }
            return isChanging;
        }

        //From no light to the most there is
        private static readonly int[] s_waterColours = MakeWaterColours();

        private static int[] MakeWaterColours()
        {
            (double Light, int Colour)[] stops = { (0, 0x061522), (0.06, 0x0A2738), (0.25, 0x114A5E), (0.55, 0x1F7F91), (0.85, 0x3BA9B4), (1, 0x58C2C6) };
            int[] colours = new int[2048];
            for (int i = 0; i < colours.Length; i++)
            {
                double light = (double)i / (colours.Length - 1);
                int next = Math.Max(1, Array.FindIndex(stops, stop => stop.Light >= light));
                double share = (light - stops[next - 1].Light) / (stops[next].Light - stops[next - 1].Light);
                colours[i] = Mix(stops[next - 1].Colour, stops[next].Colour, share);
            }
            return colours;
        }

        private static int Mix(int from, int to, double share)
        {
            int Channel(int shift)
            {
                int low = from >> shift & 255;
                return (int)Math.Round(low + ((to >> shift & 255) - low) * share) << shift;
            }
            return Channel(16) | Channel(8) | Channel(0);
        }

        /// <summary>
        /// Draw the rock, with everything else left clear, and also the ground below the world, where nothing can go.
        /// The rules go by squares, and this only rounds off their corners.
        /// </summary>
        private static BitmapSource MakeGround(Terrain terrain)
        {
            int columns = terrain.Width - 1, rows = terrain.Height - 1 + BED_ROWS;
            int detail = Math.Clamp((int)Math.Sqrt((double)MOST_GROUND_PIXELS / (columns * rows)), 1, GROUND_DETAIL);
            float[] solid = new float[columns * rows];  //how much of what is around the middle of each square is rock
            Parallel.For(0, rows, row =>
            {
                for (int column = 0; column < columns; column++)
                {
                    double sum = 0, all = 0;
                    for (int down = -1; down <= 1; down++)
                    {
                        for (int across = -1; across <= 1; across++)
                        {
                            int x = Math.Clamp(column + across, 0, columns - 1) + 1, y = Math.Max(1, row + down + 1);
                            double weight = (across == 0 ? 2 : 1) * (down == 0 ? 2 : 1);
                            sum += y >= terrain.Height || !terrain.IsOpen(x, y) ? weight : 0;
                            all += weight;
                        }
                    }
                    solid[row * columns + column] = (float)(sum / all);
                }
            });
            double Solid(double x, double y)
            {
                x = Math.Clamp(x, 0, columns - 1.001);
                y = Math.Clamp(y, 0, rows - 1.001);
                int column = (int)x, row = (int)y;
                double across = x - column, down = y - row;
                int place = row * columns + column;
                return (solid[place] * (1 - across) + solid[place + 1] * across) * (1 - down) + (solid[place + columns] * (1 - across) + solid[place + columns + 1] * across) * down;
            }

            //How much light reaches the top of the rock, without hard edges where a shadow begins
            double LitAt(double x, double y)
            {
                const int REACH = 3;
                double sum = 0;
                int column = (int)Math.Floor(x);
                for (int i = -REACH; i <= REACH + 1; i++)
                {
                    double weight = i == -REACH ? 1 - (x - column) : i == REACH + 1 ? x - column : 1;
                    sum += weight * Math.Clamp((terrain.FirstRock(Math.Clamp(column + i, 0, columns - 1) + 1) + 4 - y) / 3, 0, 1);
                }
                return sum / (2 * REACH + 1);
            }

            int width = columns * detail, height = rows * detail;
            int[] pixels = new int[width * height];
            Parallel.For(0, height, pixelY =>
            {
                double y = (pixelY + 0.5) / detail - 0.5;
                double light = Rules.LightAt((int)y + 1) / Rules.LightAt(0);
                double below = Math.Clamp((y - terrain.Height) / BED_ROWS, 0, 1);
                for (int pixelX = 0; pixelX < width; pixelX++)
                {
                    double x = (pixelX + 0.5) / detail - 0.5;
                    double amount = Solid(x, y);
                    if (amount < 0.2)
                    {
                        continue;
                    }
                    double rough = Noise(x / 1.7, y / 1.7);
                    double cover = Math.Clamp((amount + (rough - 0.5) * 0.2 - 0.5) * 6 + 0.5, 0, 1); //soft at the very edge
                    double grain = 0.5 * Noise(x / 13, y / 7) + 0.3 * Noise(x / 4.5, y / 3) + 0.2 * rough;
                    double lit = LitAt(x, y);
                    double upper = Math.Clamp(1 - Solid(x, y - 2.5), 0, 1) * (y > 2.5 ? 1 : 0);    //the top of it catches the light
                    int colour = Mix(Mix(0x171D20, 0x0C1216, below), Mix(0x4A4A43, 0x1A1F21, below), grain);
                    colour = Mix(colour, Mix(0x2C3B40, Mix(0x4A5F60, 0xA6B59C, light), lit), upper * (0.5 + lit * (0.05 + 0.3 * light)));
                    colour = Mix(colour, 0x05090C, (1 - Math.Clamp((amount - 0.5) * 3, 0, 1)) * 0.25);
                    int place = Math.Clamp((int)(x + 0.5), 0, columns - 1) + 1;
                    double deep = y + 1 - terrain.Floor(place);
                    if (terrain.VentAt(place) > 0 && deep > -2)
                    {
                        //Cracks that glow, more faintly the further down they are
                        double crack = Math.Clamp(1.4 - Math.Abs(Noise(x / 3.5 + 40, y / 5) - 0.5) / 0.05, 0, 1) * Math.Clamp(1 - deep / 18, 0, 1);
                        double strength = Math.Min(1, terrain.VentAt(place));
                        colour = Mix(colour, GLOW, strength * 0.45 * Math.Exp(-Math.Max(0, deep) / 4));
                        colour = Mix(colour, 0xFFD27A, strength * crack * 0.9);
                    }
                    int solidity = (int)(cover * 255);
                    pixels[pixelY * width + pixelX] = solidity << 24 | Mix(0, colour, cover);
                }
            });
            BitmapSource ground = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, width * 4);
            ground.Freeze();
            return ground;
        }

        private static double Noise(double x, double y)
        {
            int column = (int)Math.Floor(x), row = (int)Math.Floor(y);
            double across = x - column, down = y - row;
            across *= across * (3 - 2 * across);
            down *= down * (3 - 2 * down);
            double top = BodyArt.Mottle(column, row) * (1 - across) + BodyArt.Mottle(column + 1, row) * across;
            double bottom = BodyArt.Mottle(column, row + 1) * (1 - across) + BodyArt.Mottle(column + 1, row + 1) * across;
            return top * (1 - down) + bottom * down;
        }

        //------------------------------------------------------------ the view

        private View WholeView()
        {
            double scale = Math.Min(ActualWidth / m_columns, Math.Max(1, ActualHeight - MOST_SKY / 2) / m_rows);
            double spare = ActualHeight - m_rows * scale;
            return new View(1 / scale, 1 - (ActualWidth / scale - m_columns) / 2, 1 - Math.Min(MOST_SKY, spare * 0.3) / scale);
        }

        private View Limit(View view)
        {
            double inverse = Math.Clamp(view.Inverse, 1 / LARGEST_SCALE, Math.Max(1 / LARGEST_SCALE, WholeView().Inverse));
            double across = ActualWidth * inverse, down = ActualHeight * inverse;
            double left = across >= m_columns ? 1 - (across - m_columns) / 2 : Math.Clamp(view.Left, 1, 1 + m_columns - across);
            double highest = 1 - SKY_WHEN_ZOOMED * inverse, lowest = 1 + m_rows + BED_WHEN_ZOOMED * inverse - down;
            double top = lowest <= highest ? 1 - Math.Min(MOST_SKY, (ActualHeight - m_rows / inverse) * 0.3) * inverse : Math.Clamp(view.Top, highest, lowest);
            return new View(inverse, left, top);
        }

        private void MoveView(double share)
        {
            if (m_isFollowing && Selected != null && m_shown.TryGetValue(Selected, out Shown shown) && m_shown[Selected].Frame == m_frame)
            {
                Point middle = MiddleOf(Selected, shown);
                m_target = m_target with { Left = middle.X - ActualWidth * m_target.Inverse / 2, Top = middle.Y - ActualHeight * m_target.Inverse / 2 };
            }
            m_target = m_isWhole ? WholeView() : Limit(m_target);
            if (m_isWhole && m_view.Inverse >= m_target.Inverse * 0.999 || m_isDragging)
            {
                share = 1;
            }
            //Changing all three by the same share keeps the place under the mouse still while zooming
            View next = new View(m_view.Inverse + (m_target.Inverse - m_view.Inverse) * share, m_view.Left + (m_target.Left - m_view.Left) * share, m_view.Top + (m_target.Top - m_view.Top) * share);
            bool isThere = Math.Abs(next.Inverse / m_target.Inverse - 1) < 0.0005 && Math.Abs(next.Left - m_target.Left) < 0.1 * next.Inverse && Math.Abs(next.Top - m_target.Top) < 0.1 * next.Inverse;
            m_view = isThere ? m_target : next;
            m_isMoving |= !isThere;
        }

        private Point ToWorld(Point screen)
        {
            return new Point(m_view.Left + screen.X * m_view.Inverse, m_view.Top + screen.Y * m_view.Inverse);
        }

        public void ShowWhole()
        {
            m_isWhole = true;
            m_isFollowing = false;
            m_isStale = true;
        }

        /// <param name="times">more than 1 to zoom in</param>
        public void Zoom(double times, Point around)
        {
            Point place = ToWorld(around);
            double inverse = Math.Clamp(m_target.Inverse / times, 1 / LARGEST_SCALE, Math.Max(1 / LARGEST_SCALE, WholeView().Inverse));
            if (inverse >= WholeView().Inverse * 0.999)
            {
                ShowWhole();
                return;
            }
            m_isWhole = false;
            m_target = new View(inverse, place.X - around.X * inverse, place.Y - around.Y * inverse);
            m_isStale = true;
        }

        public void ZoomMiddle(double times)
        {
            Zoom(times, new Point(ActualWidth / 2, ActualHeight / 2));
        }

        /// <summary>
        /// Zoom in on an organism and stay with it, or let go if it is null
        /// </summary>
        public void Select(Organism organism)
        {
            m_isStale = true;
            if (organism != null)
            {
                m_isFollowing = true;
                m_isWhole = false;
                m_target = m_target with { Inverse = Math.Min(m_target.Inverse, 1 / SCALE_TO_FOLLOW) };
            }
            else
            {
                m_isFollowing = false;
            }
            if (organism != Selected)
            {
                Selected = organism;
                IsSelectedAlive = organism != null;
                SelectedGrown = BodyArt.ALL_CELLS;
                SelectedCellCount = organism?.GeneticCode.Cells.Count ?? 0;
                SelectionChanged?.Invoke();
            }
        }

        //------------------------------------------------------------ everything that lives

        /// <summary>
        /// The world moves bodies a whole square at a time. Here they glide between squares instead, and turn smoothly.
        /// </summary>
        private void MoveBodies(double share, bool isLongJump)
        {
            bool isDetailed = IsDetailed();
            if (m_picture == null || !isDetailed && Selected == null)
            {
                m_shown.Clear();
                return;
            }
            IsSelectedAlive = false;
            Rect near = new Rect(ToWorld(new Point(0, 0)), ToWorld(new Point(ActualWidth, ActualHeight)));
            near.Inflate(24, 24);
            foreach (WorldPicture.OrganismShape shape in m_picture.Organisms)
            {
                if (shape.Organism != Selected && !(isDetailed && near.Contains(shape.X, shape.Y)))
                {
                    continue;
                }
                if (shape.Organism == Selected)
                {
                    IsSelectedAlive = true;
                    SelectedGrown = shape.Grown;
                    SelectedCellCount = shape.CellCount;
                }
                double angle = shape.Facing * Math.PI / 2;
                if (!m_shown.TryGetValue(shape.Organism, out Shown shown))
                {
                    m_shown[shape.Organism] = shown = new Shown { X = shape.X, Y = shape.Y, Angle = angle };
                    if (!isLongJump && shape.Age < STEPS_TO_DRIFT / 4 && shape.Organism.Parent != null && m_shown.TryGetValue(shape.Organism.Parent, out Shown parent) && m_frame - parent.Frame <= 1)
                    {
                        StartToDrift(shown, parent, shape.Organism.Parent.GeneticCode);
                    }
                }
                double across = shape.X - shown.X, down = shape.Y - shown.Y;
                double turn = Math.IEEERemainder(angle - shown.Angle, 2 * Math.PI); //the short way round
                bool isFar = Math.Abs(across) + Math.Abs(down) > FURTHEST_TO_SMOOTH || m_frame - shown.Frame > 1;
                bool isThere = isFar || Math.Abs(across) + Math.Abs(down) + Math.Abs(turn) < 0.01;
                shown.X = isThere ? shape.X : shown.X + across * share;
                shown.Y = isThere ? shape.Y : shown.Y + down * share;
                shown.Angle = isThere ? angle : shown.Angle + turn * share;
                shown.Frame = m_frame;
                Drift(shown, isLongJump ? 1 : shape.Age / STEPS_TO_DRIFT);
                m_isMoving |= !isThere;
            }
        }

        /// <summary>
        /// A newborn really begins life a few squares from its parent. Here it is seen to bud from the nearest part of its parent, and drift there.
        /// </summary>
        private static void StartToDrift(Shown child, Shown parent, GeneticCode parentCode)
        {
            Point end = Place(child, 0, 0);
            GeneticCode.GrownCell nearest = parentCode.Cells.MinBy(cell => (Place(parent, cell.X, cell.Y) - end).LengthSquared);
            child.Parent = parent;
            child.BudX = nearest.X;
            child.BudY = nearest.Y;
        }

        private static void Drift(Shown child, double birth)
        {
            if (child.Parent == null)
            {
                return;
            }
            if (birth >= 1)
            {
                child.Parent = null;
                child.DriftX = child.DriftY = 0;
                child.Size = child.Birth = 1;
                return;
            }
            child.Birth = birth;
            if (birth < LETS_GO)
            {
                child.Bud = Place(child.Parent, child.BudX, child.BudY); //its parent may be swimming
            }
            double left = 1 - birth * birth * (3 - 2 * birth); //slowly at first, and slowly at the end
            child.DriftX = (child.Bud.X - 0.5 - child.X) * left;
            child.DriftY = (child.Bud.Y - 0.5 - child.Y) * left;
            child.Size = 1 - (1 - BUD_SIZE) * left;
        }

        private double PixelsPerUnit
        {
            get
            {
                return Math.Min(VisualTreeHelper.GetDpi(this).PixelsPerDip, MOST_PIXELS_ACROSS / Math.Max(1, ActualWidth));
            }
        }

        private bool IsDetailed()
        {
            return PixelsPerUnit / m_view.Inverse >= SMALLEST_DETAILED_SCALE;
        }

        private static Point MiddleOf(Organism organism, Shown shown)
        {
            IReadOnlyList<GeneticCode.GrownCell> cells = organism.GeneticCode.Cells;
            double x = cells.Average(cell => (double)cell.X), y = cells.Average(cell => (double)cell.Y);
            return Place(shown, x, y);
        }

        /// <summary>
        /// Where a part of the body is in the world, given where it is in the genetic code
        /// </summary>
        private static Point Place(Shown shown, double x, double y)
        {
            double cos = Math.Cos(shown.Angle), sin = Math.Sin(shown.Angle);
            return new Point(shown.X + shown.DriftX + 0.5 + (x * cos - y * sin) * shown.Size, shown.Y + shown.DriftY + 0.5 + (x * sin + y * cos) * shown.Size);
        }

        private int LightOn(int x, int y)
        {
            int place = Math.Clamp(y - 1, 0, m_rows - 1) * m_columns + Math.Clamp(x - 1, 0, m_columns - 1);
            return (int)(Painter.FULL_LIGHT * (0.6 + 0.4 * Math.Sqrt(Math.Clamp(Math.Max(m_light[place], m_warmth[place]), 0, 1)))); //never so dark that it cannot be seen
        }

        private void PaintLife()
        {
            double pixels = PixelsPerUnit;
            int width = Math.Max(1, (int)Math.Ceiling(ActualWidth * pixels)), height = Math.Max(1, (int)Math.Ceiling(ActualHeight * pixels));
            m_painter.Start(width, height);
            m_sprites.StartFrame();
            if (m_picture?.Width > 0)
            {
                double scale = pixels / m_view.Inverse;
                double left = m_view.Left, top = m_view.Top;
                bool isDetailed = IsDetailed();
                Rect visible = new Rect(left - 24, top - 24, width / scale + 48, height / scale + 48);
                foreach (WorldPicture.FoodShape food in m_picture.Foods)
                {
                    if (visible.Contains(food.X, food.Y))
                    {
                        PaintFood(food, (food.X + 0.5 - left) * scale, (food.Y + 0.5 - top) * scale, scale, isDetailed);
                    }
                }
                if (isDetailed)
                {
                    foreach (Shown shown in m_shown.Values)
                    {
                        if (shown.Parent != null && shown.Birth < LETS_GO * 1.4 && shown.Frame == m_frame)
                        {
                            PaintThread(shown, left, top, scale);
                        }
                    }
                }
                foreach (bool isSwimmer in new[] { false, true }) //swimmers in front
                {
                    foreach (WorldPicture.OrganismShape shape in m_picture.Organisms)
                    {
                        if (shape.IsSwimmer == isSwimmer && visible.Contains(shape.X, shape.Y))
                        {
                            PaintOrganism(shape, left, top, scale, isDetailed);
                        }
                    }
                }
                if (Selected != null && m_shown.TryGetValue(Selected, out Shown selected) && selected.Frame == m_frame)
                {
                    Point middle = MiddleOf(Selected, selected);
                    double reach = Selected.GeneticCode.Cells.Max(cell => (Place(selected, cell.X, cell.Y) - middle).Length) + 1.6;
                    m_painter.AddRing((middle.X - left) * scale, (middle.Y - top) * scale, Math.Max(reach * scale, 10 * pixels), 1.5 * pixels, 0xFFE45C);
                }
            }
            m_painter.Paint();
            if (m_layer == null || m_layer.PixelWidth != width || m_layer.PixelHeight != height)
            {
                m_layer = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
            }
            m_layer.WritePixels(new Int32Rect(0, 0, width, height), m_painter.Pixels, width * 4, 0);
        }

        private void PaintFood(WorldPicture.FoodShape food, double x, double y, double scale, bool isDetailed)
        {
            int light = LightOn(food.X, food.Y);
            Sprite sprite = isDetailed ? m_sprites.Food(food.Look, scale) : null;
            if (sprite != null)
            {
                double nudge = ((food.Look >> 4 & 15) / 15.0 - 0.5) * 0.4; //so that they do not lie in neat rows
                m_painter.AddSprite(sprite, x + nudge * scale, y + 0.15 * scale, 0, scale, light);
            }
            else
            {
                m_isMoving |= isDetailed; //it will be ready soon
                m_painter.AddDot(x, y, 0.4 * scale, Colours.FOOD, light);
            }
        }

        private void PaintOrganism(in WorldPicture.OrganismShape shape, double left, double top, double scale, bool isDetailed)
        {
            int light = LightOn(shape.X, shape.Y);
            if (isDetailed && m_shown.TryGetValue(shape.Organism, out Shown shown) && shown.Frame == m_frame)
            {
                Sprite sprite = m_sprites.Body(shape.Organism.Species, shape.Grown, scale);
                m_isMoving |= sprite == null;
                shown.Sprite = sprite ?? shown.Sprite; //until the new one is ready, the last will do
                if (shown.Sprite != null)
                {
                    PaintMoving(CellType.Tail, shape, shown, left, top, scale, light);
                    PaintMoving(CellType.Gill, shape, shown, left, top, scale, light);
                    Point place = Place(shown, 0, 0);
                    m_painter.AddSprite(shown.Sprite, (place.X - left) * scale, (place.Y - top) * scale, shown.Angle, scale * shown.Size, light);
                    return;
                }
                if (shown.Parent != null)
                {
                    return; //its picture will be ready in a moment
                }
            }
            for (int i = shape.FirstCell; i < shape.FirstCell + shape.CellCount; i++)
            {
                WorldPicture.CellShape cell = m_picture.Cells[i];
                double radius = cell.Type == CellType.Spike || cell.Type == CellType.Tail ? 0.4 : 0.55;
                m_painter.AddDot((cell.X + 0.5 - left) * scale, (cell.Y + 0.5 - top) * scale, radius * scale, Colours.FromAfar(cell.Type), light);
            }
        }

        /// <summary>
        /// The thread between a parent and its newborn, which gets thinner as it stretches, and then breaks in the middle
        /// </summary>
        private void PaintThread(Shown child, double left, double top, double scale)
        {
            Point from = child.Bud, to = Place(child, 0, 0);
            Vector across = to - from;
            double broken = Math.Max(0, (child.Birth - LETS_GO) / (LETS_GO * 0.4)); //how much of it has drawn back
            double thickest = 0.14 / (1 + 0.35 * across.Length);
            Vector sag = new Vector(-across.Y, across.X) * 0.16;     //so that it curves, and is not as stiff as a stick
            int light = LightOn((int)from.X, (int)from.Y);
            int dots = (int)Math.Ceiling(across.Length * scale / 1.5);
            for (int i = 0; i <= dots; i++)
            {
                double along = (double)i / Math.Max(1, dots);
                double toMiddle = 1 - Math.Abs(2 * along - 1);  //0 at the ends
                if (toMiddle <= 1 - broken)
                {
                    Point place = from + across * along + sag * Math.Sin(along * Math.PI);
                    m_painter.AddDot((place.X - left) * scale, (place.Y - top) * scale, Math.Max(0.4, thickest * (1 - 0.6 * toMiddle) * scale), THREAD, light);
                }
            }
        }

        /// <summary>
        /// Tails, which beat as it swims, or the plumes of gills, which always sway
        /// </summary>
        private void PaintMoving(CellType type, in WorldPicture.OrganismShape shape, Shown shown, double left, double top, double scale, int light)
        {
            IReadOnlyList<GeneticCode.GrownCell> cells = shape.Organism.GeneticCode.Cells;
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i].Type != type || (shape.Grown >> i & 1) == 0)
                {
                    continue;
                }
                int start = cells[i].X * 5 + cells[i].Y * 3;
                Sprite part = type == CellType.Gill ? m_sprites.Plume(start + shape.X + (int)(m_picture.Step * PLUME_SWAYS), scale) :
                    m_sprites.Tail(shape.IsSwimmer ? start + (int)(m_picture.Step * TAIL_BEATS) : start, scale);
                m_isMoving |= part == null;
                if (part != null)
                {
                    Point middle = BodyArt.MiddleOf(cells[i].X, cells[i].Y);
                    Point root = Place(shown, middle.X, middle.Y);
                    double lean = type == CellType.Gill ? BodyArt.PlumeAngle(shape.Organism.GeneticCode, cells[i].X, cells[i].Y) : 0;
                    m_painter.AddSprite(part, (root.X - left) * scale, (root.Y - top) * scale, shown.Angle + lean, scale * shown.Size, light);
                }
            }
        }

        protected override void OnRender(DrawingContext drawing)
        {
            drawing.DrawRectangle(s_deep, null, new Rect(0, 0, ActualWidth, ActualHeight)); //also so that the mouse is noticed everywhere
            if (m_water == null)
            {
                return;
            }
            double scale = 1 / m_view.Inverse;
            double left = (1 - m_view.Left) * scale, top = (1 - m_view.Top) * scale;
            double width = m_columns * scale, height = m_rows * scale;
            if (top > 0)
            {
                drawing.DrawRectangle(s_sky, null, new Rect(0, 0, ActualWidth, top + 1));
            }
            drawing.DrawImage(m_water, new Rect(left, top, width, height));
            drawing.DrawImage(m_ground, new Rect(left, top, width, height + BED_ROWS * scale));
            drawing.DrawImage(m_layer, new Rect(0, 0, m_layer.PixelWidth / PixelsPerUnit, m_layer.PixelHeight / PixelsPerUnit));
        }

        //------------------------------------------------------------ mouse and keys

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            Zoom(Math.Pow(ZOOM_EACH_NOTCH, e.Delta / 120.0), e.GetPosition(this));
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();
            m_pressedAt = m_draggedTo = e.GetPosition(this);
            m_isPressed = CaptureMouse();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!m_isPressed)
            {
                return;
            }
            Point now = e.GetPosition(this);
            if (!m_isDragging && (now - m_pressedAt).Length < DRAG_STARTS)
            {
                return;
            }
            m_isDragging = true;
            Cursor = Cursors.SizeAll;
            Move(m_draggedTo - now);
            m_draggedTo = now;
        }

        private void Move(Vector distance)
        {
            m_isFollowing = false;
            if (!m_isWhole)
            {
                m_target = Limit(m_target with { Left = m_target.Left + distance.X * m_target.Inverse, Top = m_target.Top + distance.Y * m_target.Inverse });
                m_isStale = true;
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            bool isClick = m_isPressed && !m_isDragging;
            ReleaseMouseCapture();
            if (isClick)
            {
                Organism organism = OrganismAt(e.GetPosition(this));
                if (organism != null || Selected != null)
                {
                    Select(organism);
                }
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            m_isPressed = m_isDragging = false;
            Cursor = null;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            double far = ActualWidth / 8;
            e.Handled = true;
            switch (e.Key)
            {
                case Key.Left: Move(new Vector(-far, 0)); break;
                case Key.Right: Move(new Vector(far, 0)); break;
                case Key.Up: Move(new Vector(0, -far)); break;
                case Key.Down: Move(new Vector(0, far)); break;
                case Key.Add: case Key.OemPlus: ZoomMiddle(ZOOM_EACH_NOTCH); break;
                case Key.Subtract: case Key.OemMinus: ZoomMiddle(1 / ZOOM_EACH_NOTCH); break;
                case Key.Home: ShowWhole(); break;
                case Key.Escape: Select(null); break;
                default: e.Handled = false; break;
            }
        }

        /// <summary>
        /// The organism nearest to a place on the screen, or null if none is close
        /// </summary>
        public Organism OrganismAt(Point screen)
        {
            if (m_picture == null)
            {
                return null;
            }
            Point place = ToWorld(screen);
            double nearest = Math.Max(0.8, CLICK_REACH * m_view.Inverse);
            Organism found = null;
            foreach (WorldPicture.OrganismShape shape in m_picture.Organisms)
            {
                Shown shown = m_shown.GetValueOrDefault(shape.Organism); //a newborn is clicked where it is seen
                for (int i = shape.FirstCell; i < shape.FirstCell + shape.CellCount; i++)
                {
                    double distance = (new Point(m_picture.Cells[i].X + 0.5 + (shown?.DriftX ?? 0), m_picture.Cells[i].Y + 0.5 + (shown?.DriftY ?? 0)) - place).Length;
                    if (distance < nearest)
                    {
                        nearest = distance;
                        found = shape.Organism;
                    }
                }
            }
            return found;
        }
    }
}
