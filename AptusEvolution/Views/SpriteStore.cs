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
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Evolution
{
    /// <summary>
    /// A small finished picture, to be painted many times
    /// </summary>
    public class Sprite
    {
        public int[] Pixels;        //null until it has been drawn. Colours are already multiplied by how solid they are
        public int Width;
        public int Height;
        public double OriginX;      //the middle of the first cell
        public double OriginY;
        public double CellSize;     //in pixels
        public volatile bool IsReady;
        public long LastUsed;       //the frame
    }

    /// <summary>
    /// Draws each kind of body once, on a thread of its own, and keeps the picture. Drawing them afresh every frame would be far too slow.
    /// </summary>
    public class SpriteStore
    {
        private const double EDGE = 1.3;                        //in cells, so that spikes and leaves fit
        private const long MOST_PIXELS = 30_000_000;            //about 120 MB
        private const int FRAMES_BEFORE_FORGOTTEN = 600;
        private const int FRAMES_WORTH_DRAWING = 30;            //if it has not been wanted for this long, it must have left the screen
        private static readonly int[] s_cellSizes = { 8, 16, 32, 64 };
        private const int FOOD_LOOKS = 4;

        //A body is known by its species and which cells it has. Tails, plumes and food are not part of any, and use these
        private static readonly object s_tail = new object();
        private static readonly object s_plume = new object();
        private static readonly object s_food = new object();

        private readonly record struct Key(object Subject, ulong Detail, int CellSize);
        private readonly record struct Work(Key Key, GeneticCode Code, double Hue, Sprite Sprite);

        private readonly Dictionary<Key, Sprite> m_sprites = new Dictionary<Key, Sprite>(); //only used by the window's thread
        private readonly BlockingCollection<Work> m_wanted = new BlockingCollection<Work>();
        private long m_frame;
        private long m_pixels;

        public int Count
        {
            get
            {
                return m_sprites.Count;
            }
        }

        public SpriteStore()
        {
            Thread artist = new Thread(DrawAll) { IsBackground = true, Name = "Draws bodies", Priority = ThreadPriority.BelowNormal };
            artist.SetApartmentState(ApartmentState.STA); //needed to draw at all
            artist.Start();
        }

        public void Close()
        {
            m_wanted.CompleteAdding();
        }

        /// <summary>
        /// Call this once for each frame, before asking for any
        /// </summary>
        public void StartFrame()
        {
            long frame = Interlocked.Increment(ref m_frame);
            if (frame % FRAMES_BEFORE_FORGOTTEN == 0 || Interlocked.Read(ref m_pixels) > MOST_PIXELS && frame % 60 == 0)
            {
                int keepFor = Interlocked.Read(ref m_pixels) > MOST_PIXELS ? 1 : FRAMES_BEFORE_FORGOTTEN;
                foreach ((Key key, Sprite sprite) in m_sprites.Where(pair => pair.Value.IsReady && frame - pair.Value.LastUsed > keepFor).ToList())
                {
                    m_sprites.Remove(key);
                    Interlocked.Add(ref m_pixels, -sprite.Pixels.Length);
                }
            }
        }

        private static int CellSizeFor(double scale)
        {
            return s_cellSizes.FirstOrDefault(size => size >= scale, s_cellSizes[^1]);
        }

        /// <summary>
        /// Null if it has not been drawn yet
        /// </summary>
        /// <param name="scale">pixels for each cell</param>
        public Sprite Body(World.Species species, ulong grown, double scale)
        {
            return Find(new Key(species, grown, CellSizeFor(scale)), species.GeneticCode, species.Hue);
        }

        public Sprite Tail(int phase, double scale)
        {
            return Find(new Key(s_tail, (ulong)(phase & (BodyArt.TAIL_PHASES - 1)), CellSizeFor(scale)), null, 0);
        }

        public Sprite Plume(int phase, double scale)
        {
            return Find(new Key(s_plume, (ulong)(phase & (BodyArt.TAIL_PHASES - 1)), CellSizeFor(scale)), null, 0);
        }

        public Sprite Food(int look, double scale)
        {
            return Find(new Key(s_food, (ulong)(look & (FOOD_LOOKS - 1)), CellSizeFor(scale)), null, 0);
        }

        private Sprite Find(Key key, GeneticCode code, double hue)
        {
            long frame = Interlocked.Read(ref m_frame);
            if (m_sprites.TryGetValue(key, out Sprite sprite))
            {
                long unused = frame - Interlocked.Exchange(ref sprite.LastUsed, frame);
                if (sprite.IsReady)
                {
                    return sprite;
                }
                if (unused <= FRAMES_WORTH_DRAWING)
                {
                    return null; //still waiting for it
                }
            }
            sprite = new Sprite { LastUsed = frame };
            m_sprites[key] = sprite;
            m_wanted.Add(new Work(key, code, hue, sprite));
            return null;
        }

        private void DrawAll()
        {
            foreach (Work work in m_wanted.GetConsumingEnumerable())
            {
                if (Interlocked.Read(ref m_frame) - Interlocked.Read(ref work.Sprite.LastUsed) <= FRAMES_WORTH_DRAWING)
                {
                    DrawOne(work);
                    Interlocked.Add(ref m_pixels, work.Sprite.Pixels.Length);
                    work.Sprite.IsReady = true;
                }
            }
        }

        private static void DrawOne(Work work)
        {
            int size = work.Key.CellSize;
            Rect bounds;
            if (work.Key.Subject == s_tail)
            {
                bounds = new Rect(-0.8, -0.5, 1.6, BodyArt.TAIL_LENGTH + 0.6);
            }
            else if (work.Key.Subject == s_plume)
            {
                bounds = new Rect(-BodyArt.PLUME_LENGTH, -BodyArt.PLUME_LENGTH - 0.2, 2 * BodyArt.PLUME_LENGTH, BodyArt.PLUME_LENGTH + 0.4);
            }
            else if (work.Key.Subject == s_food)
            {
                bounds = new Rect(-0.7, -0.5, 1.4, 1);
            }
            else
            {
                IEnumerable<Point> cells = work.Code.Cells.Where((cell, i) => (work.Key.Detail >> i & 1) != 0).Select(cell => BodyArt.MiddleOf(cell.X, cell.Y)).DefaultIfEmpty();
                bounds = new Rect(new Point(cells.Min(cell => cell.X), cells.Min(cell => cell.Y)), new Point(cells.Max(cell => cell.X), cells.Max(cell => cell.Y)));
                bounds.Inflate(EDGE, EDGE);
            }
            Sprite sprite = work.Sprite;
            sprite.CellSize = size;
            sprite.Width = (int)Math.Ceiling(bounds.Width * size);
            sprite.Height = (int)Math.Ceiling(bounds.Height * size);
            sprite.OriginX = -bounds.X * size;
            sprite.OriginY = -bounds.Y * size;
            Point origin = new Point(sprite.OriginX, sprite.OriginY);

            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext drawing = visual.RenderOpen())
            {
                if (work.Key.Subject == s_tail)
                {
                    BodyArt.DrawTail(drawing, origin, size, (int)work.Key.Detail);
                }
                else if (work.Key.Subject == s_plume)
                {
                    BodyArt.DrawPlume(drawing, origin, size, (int)work.Key.Detail);
                }
                else if (work.Key.Subject == s_food)
                {
                    BodyArt.DrawFood(drawing, origin, size, (int)work.Key.Detail);
                }
                else
                {
                    BodyArt.Draw(drawing, work.Code, work.Key.Detail, work.Hue, origin, size, false);
                }
            }
            RenderTargetBitmap picture = new RenderTargetBitmap(sprite.Width, sprite.Height, 96, 96, PixelFormats.Pbgra32);
            picture.Render(visual);
            int[] pixels = new int[sprite.Width * sprite.Height];
            picture.CopyPixels(pixels, sprite.Width * 4, 0);
            sprite.Pixels = pixels;
        }
    }
}
