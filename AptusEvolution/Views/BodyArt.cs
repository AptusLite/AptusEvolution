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
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Evolution
{
    /// <summary>
    /// Draws bodies so that they look alive. The cells join into one soft body, but each can still be made out, and looks like what it does.
    /// Everything is laid out as in the genetic code, so the front is at the top.
    /// </summary>
    public static class BodyArt
    {
        public const ulong ALL_CELLS = ulong.MaxValue;
        public const int TAIL_PHASES = 16;      //pictures in one wave of a tail
        public const double TAIL_LENGTH = 2.1;  //in cells
        public const double PLUME_LENGTH = 1.3;
        private const double SMALLEST_DETAILED_CELL = 7;
        private const double BEND = 0.14;       //so that bodies are not perfectly straight

        //The skin of an organism drifts around these as its family changes
        private static readonly int[] s_skins = { 0xD98E6A, 0xCF7F86, 0xB57FA8, 0x9487BE, 0x7FA0B8, 0x8FAE92, 0xC7B273, 0xD9A066 };
        private static readonly int[] s_plantSkins = { 0x4E9B4A, 0x6FAF45, 0x93BE52, 0x74AE6A, 0x4C9A70, 0x3F8F60 };
        private static readonly Color s_shadow = ColourOf(0x050B12);
        private static readonly Color s_tail = ColourOf(0x8FA6E8);
        private static readonly Color s_gill = ColourOf(0xD62C47);
        private static readonly Color s_gillRoot = ColourOf(0x5E1022);
        private static readonly Pen s_newCell = Colours.PenOf(0xFFE45C, 2);

        private static Color ColourOf(int colour)
        {
            return Color.FromRgb((byte)(colour >> 16), (byte)(colour >> 8), (byte)colour);
        }

        private static Color Mix(Color from, Color to, double share)
        {
            return Color.FromRgb((byte)(from.R + (to.R - from.R) * share), (byte)(from.G + (to.G - from.G) * share), (byte)(from.B + (to.B - from.B) * share));
        }

        private static Brush BrushOf(Color colour)
        {
            SolidColorBrush brush = new SolidColorBrush(colour);
            brush.Freeze();
            return brush;
        }

        /// <param name="hue">from 0 to 1, going round in a circle</param>
        public static Color SkinOf(GeneticCode code, double hue)
        {
            bool isPlant = code.Cells.Count(cell => cell.Type == CellType.Leaf) * 2 >= code.Cells.Count;
            int[] skins = isPlant ? s_plantSkins : s_skins;
            double place = (hue - Math.Floor(hue)) * skins.Length;
            int first = Math.Min((int)place, skins.Length - 1);
            return Mix(ColourOf(skins[first]), ColourOf(skins[(first + 1) % skins.Length]), place - first);
        }

        /// <summary>
        /// The middle of a cell, in cells from the middle of the first one
        /// </summary>
        public static Point MiddleOf(int x, int y)
        {
            return new Point(x + BEND * (Math.Sin(y * 1.3 + 1) - Math.Sin(1)), y + BEND * (Math.Sin(x * 1.3 + 2) - Math.Sin(2)));
        }

        private static double RadiusOf(CellType type)
        {
            return type switch
            {
                CellType.Leaf => 0.22,
                CellType.Tail => 0.26,
                CellType.Spike => 0.3,
                CellType.Gill => 0.34,
                CellType.Shell => 0.5,
                _ => 0.45
            };
        }

        /// <summary>
        /// Draw a body, with the middle of its first cell at the given place
        /// </summary>
        /// <param name="grown">a bit for each cell of the code, which is 1 if the organism has that cell</param>
        public static void Draw(DrawingContext drawing, GeneticCode code, ulong grown, double hue, Point place, double size, bool hasMovingParts)
        {
            Dictionary<(int X, int Y), CellType> cells = new Dictionary<(int X, int Y), CellType>();
            for (int i = 0; i < code.Cells.Count; i++)
            {
                if ((grown >> i & 1) != 0)
                {
                    cells[(code.Cells[i].X, code.Cells[i].Y)] = code.Cells[i].Type;
                }
            }
            Color skin = SkinOf(code, hue);

            if (hasMovingParts)
            {
                foreach (((int x, int y), CellType type) in cells.Where(cell => cell.Value == CellType.Tail))
                {
                    DrawTail(drawing, At(x, y), size, (x * 5 + y * 3) & (TAIL_PHASES - 1));
                }
                foreach (((int x, int y), CellType type) in cells.Where(cell => cell.Value == CellType.Gill))
                {
                    Point root = At(x, y);
                    drawing.PushTransform(new RotateTransform(PlumeAngle(code, x, y) * 180 / Math.PI, root.X, root.Y));
                    DrawPlume(drawing, root, size, (x * 5 + y * 3) & (TAIL_PHASES - 1));
                    drawing.Pop();
                }
            }
            foreach (((int x, int y), CellType type) in cells.Where(cell => cell.Value == CellType.Spike))
            {
                DrawSpike(drawing, At(x, y), size, Outwards(x, y, new Vector(0, -1)));
            }
            if (size >= SMALLEST_DETAILED_CELL)
            {
                DrawSkin(0.05, Mix(skin, s_shadow, 0.6));
                DrawSkin(0, skin);
                DrawSkin(-0.1, Mix(skin, Colors.White, 0.13));
                DrawSkin(-0.2, Mix(skin, Colors.White, 0.24));
            }
            else
            {
                DrawSkin(0, skin);
            }
            foreach (((int x, int y), CellType type) in cells)
            {
                switch (type)
                {
                    case CellType.Leaf:
                        Vector direction = Outwards(x, y, new Vector()) + new Vector(0, -0.8);
                        DrawLeaf(drawing, At(x, y), size, direction.Length < 0.1 ? new Vector(1, 0) : direction, Mottle(x, y));
                        break;
                    case CellType.Mouth:
                        DrawMouth(drawing, At(x, y), size);
                        break;
                    case CellType.Eye:
                        DrawEye(drawing, At(x, y), size);
                        break;
                    case CellType.Shell:
                        DrawShell(drawing, At(x, y), size);
                        break;
                    case CellType.Gill:
                        drawing.DrawEllipse(BrushOf(s_gillRoot), null, At(x, y), 0.27 * size, 0.27 * size);
                        break;
                }
            }

            Point At(int x, int y)
            {
                Point middle = MiddleOf(x, y);
                return new Point(place.X + middle.X * size, place.Y + middle.Y * size);
            }

            //Away from the cells beside it
            Vector Outwards(int x, int y, Vector otherwise)
            {
                Vector away = new Vector();
                foreach ((int across, int down) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    if (cells.ContainsKey((x + across, y + down)))
                    {
                        away -= new Vector(across, down);
                    }
                }
                if (away.Length < 0.1)
                {
                    bool isInRow = cells.ContainsKey((x + 1, y)) && !cells.ContainsKey((x, y + 1));
                    return isInRow ? new Vector(0, -1) : cells.ContainsKey((x, y + 1)) && !cells.ContainsKey((x + 1, y)) ? new Vector(1, 0) : otherwise;
                }
                away.Normalize();
                return away;
            }

            //One shape around all of the cells. Each cell is a circle, and smooth waists join those side by side
            void DrawSkin(double grow, Color colour)
            {
                StreamGeometry shape = new StreamGeometry { FillRule = FillRule.Nonzero };
                using (StreamGeometryContext context = shape.Open())
                {
                    foreach (((int x, int y), CellType type) in cells)
                    {
                        Point middle = At(x, y);
                        double radius = Math.Max(0.04, RadiusOf(type) + grow) * size;
                        context.BeginFigure(new Point(middle.X - radius, middle.Y), true, true);
                        context.ArcTo(new Point(middle.X + radius, middle.Y), new Size(radius, radius), 0, false, SweepDirection.Clockwise, false, true);
                        context.ArcTo(new Point(middle.X - radius, middle.Y), new Size(radius, radius), 0, false, SweepDirection.Clockwise, false, true);
                        Join(x + 1, y);
                        Join(x, y + 1);
                        if (cells.ContainsKey((x + 1, y)) && cells.ContainsKey((x, y + 1)) && cells.ContainsKey((x + 1, y + 1)))
                        {
                            context.BeginFigure(middle, true, true); //fill the gap between four
                            context.PolyLineTo(new Point[] { At(x + 1, y), At(x + 1, y + 1), At(x, y + 1) }, false, true);
                        }

                        void Join(int otherX, int otherY)
                        {
                            if (!cells.TryGetValue((otherX, otherY), out CellType otherType))
                            {
                                return;
                            }
                            Point other = At(otherX, otherY);
                            double otherRadius = Math.Max(0.04, RadiusOf(otherType) + grow) * size;
                            Vector along = other - middle;
                            along.Normalize();
                            Vector side = new Vector(-along.Y, along.X);
                            Point waist = middle + (other - middle) / 2;
                            double waistRadius = Math.Min(radius, otherRadius) * 0.82;
                            context.BeginFigure(middle - side * radius, true, true);
                            context.QuadraticBezierTo(waist - side * waistRadius, other - side * otherRadius, false, true);
                            context.LineTo(other + side * otherRadius, false, true);
                            context.QuadraticBezierTo(waist + side * waistRadius, middle + side * radius, false, true);
                        }
                    }
                }
                shape.Freeze();
                drawing.DrawGeometry(BrushOf(colour), null, shape);
            }
        }

        /// <summary>
        /// A number from 0 to 1 that looks random, but is always the same for the same place
        /// </summary>
        public static double Mottle(int x, int y)
        {
            uint mixed = unchecked((uint)(x * 374761393 + y * 668265263));
            mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177);
            return ((mixed ^ (mixed >> 16)) & 0xFFFF) / 65535.0;
        }

        public static void DrawTail(DrawingContext drawing, Point root, double size, int phase)
        {
            const int POINTS = 12;
            List<Point> left = new List<Point>();
            List<Point> right = new List<Point>();
            for (int i = 0; i <= POINTS; i++)
            {
                double along = (double)i / POINTS;
                double sway = Math.Sin(along * 6 - phase * 2 * Math.PI / TAIL_PHASES) * 0.32 * along;
                double half = 0.22 * (1 - along) + 0.03;
                double y = root.Y + (along * TAIL_LENGTH - 0.05) * size;
                left.Add(new Point(root.X + (sway - half) * size, y));
                right.Add(new Point(root.X + (sway + half) * size, y));
            }
            right.Reverse();
            drawing.DrawGeometry(BrushOf(s_tail), size >= SMALLEST_DETAILED_CELL ? PenOf(Mix(s_tail, s_shadow, 0.5), size * 0.05) : null, Shape(left.Concat(right)));
        }

        /// <summary>
        /// How far to the right the plume of a gill leans, from pointing forwards. It grows away from the cells beside it, so as not to hide them.
        /// </summary>
        public static double PlumeAngle(GeneticCode code, int x, int y)
        {
            int across = 0, down = 0;
            foreach (GeneticCode.GrownCell cell in code.Cells)
            {
                if (Math.Abs(cell.X - x) + Math.Abs(cell.Y - y) == 1)
                {
                    across -= cell.X - x;
                    down -= cell.Y - y;
                }
            }
            return Math.Atan2(across, -down);
        }

        /// <summary>
        /// The feathery plume of a gill, which sways in the water
        /// </summary>
        public static void DrawPlume(DrawingContext drawing, Point root, double size, int phase)
        {
            const int SIDE = 3; //strands to each side of the middle one
            bool isDetailed = size >= SMALLEST_DETAILED_CELL;
            for (int i = -SIDE; i <= SIDE; i++)
            {
                double sway = 0.16 * Math.Sin(phase * 2 * Math.PI / TAIL_PHASES + i * 0.5);
                double angle = i * 0.27 + sway;
                double length = (PLUME_LENGTH - 0.045 * i * i) * size;
                Vector up = new Vector(Math.Sin(i * 0.16), -Math.Cos(i * 0.16));
                Point tip = root + new Vector(Math.Sin(angle), -Math.Cos(angle)) * length;
                Point bend = root + up * length * 0.6;
                StreamGeometry strand = new StreamGeometry();
                using (StreamGeometryContext context = strand.Open())
                {
                    context.BeginFigure(root, false, false);
                    context.QuadraticBezierTo(bend, tip, true, true);
                }
                strand.Freeze();
                Color colour = Mix(s_gill, Colors.White, 0.07 * (SIDE - Math.Abs(i)));
                if (isDetailed)
                {
                    drawing.DrawGeometry(null, RoundPenOf(s_gillRoot, size * 0.2), strand);
                }
                drawing.DrawGeometry(null, RoundPenOf(colour, size * 0.13), strand);
                drawing.DrawEllipse(BrushOf(Mix(colour, Colors.White, 0.45)), null, tip, 0.075 * size, 0.075 * size);
            }
        }

        private static Pen RoundPenOf(Color colour, double thickness)
        {
            Pen pen = new Pen(BrushOf(colour), thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            return pen;
        }

        private static void DrawSpike(DrawingContext drawing, Point middle, double size, Vector direction)
        {
            Vector side = new Vector(-direction.Y, direction.X);
            Point root = middle - direction * 0.1 * size;
            Point tip = middle + direction * 1.05 * size;
            StreamGeometry shape = new StreamGeometry();
            using (StreamGeometryContext context = shape.Open())
            {
                context.BeginFigure(tip, true, true);
                context.QuadraticBezierTo(middle + side * 0.15 * size, root + side * 0.26 * size, true, true);
                context.LineTo(root - side * 0.26 * size, true, true);
                context.QuadraticBezierTo(middle - side * 0.15 * size, tip, true, true);
            }
            shape.Freeze();
            drawing.DrawGeometry(Colours.BrushOf(CellType.Spike), size >= SMALLEST_DETAILED_CELL ? Colours.PenOf(0x6B5B4A, size * 0.05) : null, shape);
        }

        private static void DrawLeaf(DrawingContext drawing, Point middle, double size, Vector direction, double shade)
        {
            direction.Normalize();
            Vector side = new Vector(-direction.Y, direction.X);
            Point root = middle - direction * 0.5 * size;
            Point tip = middle + direction * 0.75 * size;
            StreamGeometry shape = new StreamGeometry();
            using (StreamGeometryContext context = shape.Open())
            {
                context.BeginFigure(root, true, true);
                context.QuadraticBezierTo(middle + side * 0.65 * size, tip, true, true);
                context.QuadraticBezierTo(middle - side * 0.65 * size, root, true, true);
            }
            shape.Freeze();
            bool isDetailed = size >= SMALLEST_DETAILED_CELL;
            drawing.DrawGeometry(BrushOf(Mix(ColourOf(0x46A64F), ColourOf(0xA9D862), shade)), isDetailed ? Colours.PenOf(0x1C5A30, size * 0.05) : null, shape);
            if (isDetailed)
            {
                drawing.DrawLine(Colours.PenOf(0xCDE9A0, size * 0.05), root + direction * 0.15 * size, tip - direction * 0.25 * size);
            }
        }

        private static void DrawMouth(DrawingContext drawing, Point middle, double size)
        {
            const int TEETH = 6;
            drawing.DrawEllipse(Colours.BrushOf(CellType.Mouth), null, middle, 0.35 * size, 0.35 * size);
            drawing.DrawEllipse(Colours.BrushOf(0x5A1420), null, middle, 0.23 * size, 0.23 * size);
            if (size < SMALLEST_DETAILED_CELL)
            {
                return;
            }
            Pen tooth = Colours.PenOf(0xFFE9DC, size * 0.06);
            for (int i = 0; i < TEETH; i++)
            {
                double angle = i * 2 * Math.PI / TEETH;
                Vector direction = new Vector(Math.Cos(angle), Math.Sin(angle)) * size;
                drawing.DrawLine(tooth, middle + direction * 0.26, middle + direction * 0.13);
            }
        }

        private static void DrawEye(DrawingContext drawing, Point middle, double size)
        {
            drawing.DrawEllipse(Colours.BrushOf(CellType.Eye), size >= SMALLEST_DETAILED_CELL ? Colours.PenOf(0x3A3040, size * 0.05) : null, middle, 0.36 * size, 0.36 * size);
            drawing.DrawEllipse(Colours.BrushOf(0x2A6F97), null, middle + new Vector(0, -0.1 * size), 0.21 * size, 0.21 * size); //looking the way it swims
            drawing.DrawEllipse(Brushes.Black, null, middle + new Vector(0, -0.13 * size), 0.12 * size, 0.12 * size);
            drawing.DrawEllipse(Brushes.White, null, middle + new Vector(-0.1 * size, -0.2 * size), 0.05 * size, 0.05 * size);
        }

        private static void DrawShell(DrawingContext drawing, Point middle, double size)
        {
            bool isDetailed = size >= SMALLEST_DETAILED_CELL;
            drawing.DrawEllipse(Colours.BrushOf(CellType.Shell), isDetailed ? Colours.PenOf(0x3D3932, size * 0.06) : null, middle, 0.48 * size, 0.48 * size);
            if (isDetailed)
            {
                drawing.DrawEllipse(null, Colours.PenOf(0xD8CFBE, size * 0.06), middle, 0.31 * size, 0.31 * size);
                drawing.DrawEllipse(null, Colours.PenOf(0xC4BBAA, size * 0.05), middle, 0.14 * size, 0.14 * size);
            }
        }

        /// <param name="look">any number. Each of a few scraps looks slightly different</param>
        public static void DrawFood(DrawingContext drawing, Point middle, double size, int look)
        {
            double width = 0.34 + 0.05 * look;
            drawing.DrawEllipse(Colours.BrushOf(0x6E4132), null, middle, width * size, 0.3 * size);
            drawing.DrawEllipse(Colours.BrushOf(Colours.FOOD), null, middle + new Vector(0, -0.05 * size), (width - 0.06) * size, 0.22 * size);
            drawing.DrawEllipse(Colours.BrushOf(0xD09A72), null, middle + new Vector((0.04 * look - 0.1) * size, -0.11 * size), 0.14 * size, 0.08 * size);
        }

        private static Pen PenOf(Color colour, double thickness)
        {
            Pen pen = new Pen(BrushOf(colour), thickness);
            pen.Freeze();
            return pen;
        }

        private static StreamGeometry Shape(IEnumerable<Point> points)
        {
            List<Point> all = points.ToList();
            StreamGeometry shape = new StreamGeometry();
            using (StreamGeometryContext context = shape.Open())
            {
                context.BeginFigure(all[0], true, true);
                context.PolyLineTo(all.GetRange(1, all.Count - 1), true, true);
            }
            shape.Freeze();
            return shape;
        }

        /// <summary>
        /// Draw a whole body as large as fits, up to a limit
        /// </summary>
        /// <param name="before">if given, the cells that this one did not have are circled, and any that have gone are hollow</param>
        public static void DrawToFit(DrawingContext drawing, GeneticCode code, ulong grown, double hue, Rect space, double largestCell, bool isCentred, GeneticCode before)
        {
            List<(CellType Type, int X, int Y)> old = before == null ? null : CellsBefore(code, before);
            List<(CellType Type, int X, int Y)> lost = new List<(CellType, int, int)>();
            if (old != null)
            {
                lost = old.FindAll(cell => !code.Cells.Any(now => now.X == cell.X && now.Y == cell.Y));
            }
            //Only what stands out of a cell needs more room than the cell itself
            List<Rect> all = new List<Rect>();
            foreach (GeneticCode.GrownCell cell in code.Cells)
            {
                Point middle = MiddleOf(cell.X, cell.Y);
                double reach = cell.Type == CellType.Spike ? 1.05 : cell.Type == CellType.Gill ? PLUME_LENGTH : cell.Type == CellType.Leaf ? 0.8 : 0.55;
                all.Add(new Rect(middle.X - reach, middle.Y - reach, 2 * reach, 2 * reach + (cell.Type == CellType.Tail ? TAIL_LENGTH - 0.6 : 0)));
            }
            all.AddRange(lost.Select(cell => new Rect(MiddleOf(cell.X, cell.Y) - new Vector(0.5, 0.5), new Size(1, 1))));
            Rect bounds = all.Aggregate(Rect.Union);

            double size = Math.Min(largestCell, Math.Min(space.Width / bounds.Width, space.Height / bounds.Height));
            double x = space.X + (isCentred ? (space.Width - size * bounds.Width) / 2 : 0) - bounds.X * size;
            double y = space.Y + (space.Height - size * bounds.Height) / 2 - bounds.Y * size;
            foreach ((CellType type, int cellX, int cellY) in lost)
            {
                drawing.DrawEllipse(null, Colours.PenOf(0x9DB8BD, 1), PlaceOf(cellX, cellY), size * 0.38, size * 0.38);
            }
            Draw(drawing, code, grown, hue, new Point(x, y), size, true);
            if (old != null)
            {
                foreach (GeneticCode.GrownCell cell in code.Cells.Where(cell => !old.Contains((cell.Type, cell.X, cell.Y))))
                {
                    drawing.DrawEllipse(null, s_newCell, PlaceOf(cell.X, cell.Y), size * 0.52, size * 0.52);
                }
            }

            Point PlaceOf(int cellX, int cellY)
            {
                Point middle = MiddleOf(cellX, cellY);
                return new Point(x + middle.X * size, y + middle.Y * size);
            }
        }

        /// <summary>
        /// The cells of an earlier body, moved to where they match most of this one. Otherwise a new first cell would make it look all new.
        /// </summary>
        private static List<(CellType Type, int X, int Y)> CellsBefore(GeneticCode code, GeneticCode before)
        {
            HashSet<(CellType, int, int)> now = code.Cells.Select(cell => (cell.Type, cell.X, cell.Y)).ToHashSet();
            List<(int X, int Y)> moves = code.Cells.SelectMany(cell => before.Cells.Where(old => old.Type == cell.Type).Select(old => (cell.X - old.X, cell.Y - old.Y))).Distinct().ToList();
            (int moveX, int moveY) = moves.Prepend((0, 0)).MaxBy(move => before.Cells.Count(old => now.Contains((old.Type, old.X + move.Item1, old.Y + move.Item2))));
            return before.Cells.Select(old => (old.Type, old.X + moveX, old.Y + moveY)).ToList();
        }
    }

    /// <summary>
    /// A picture of one body
    /// </summary>
    public class BodyPicture : FrameworkElement
    {
        private const double EDGE = 6;
        private GeneticCode m_code;
        private ulong m_grown;
        private double m_hue;
        private GeneticCode m_before;

        public double LargestCell { get; set; } = 20;

        public GeneticCode Code
        {
            get
            {
                return m_code;
            }
        }

        /// <param name="code">null to show nothing</param>
        /// <param name="before">the body that this one came from, to show what has changed</param>
        public void Show(GeneticCode code, double hue = 0, ulong grown = BodyArt.ALL_CELLS, GeneticCode before = null)
        {
            if (code != m_code || hue != m_hue || grown != m_grown || before != m_before)
            {
                m_code = code;
                m_hue = hue;
                m_grown = grown;
                m_before = before;
                InvalidateVisual();
            }
        }

        protected override void OnRender(DrawingContext drawing)
        {
            if (m_code != null && ActualWidth > 2 * EDGE && ActualHeight > 2 * EDGE)
            {
                BodyArt.DrawToFit(drawing, m_code, m_grown, m_hue, new Rect(EDGE, EDGE, ActualWidth - 2 * EDGE, ActualHeight - 2 * EDGE), LargestCell, true, m_before);
            }
        }
    }
}
