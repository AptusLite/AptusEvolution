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
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Evolution
{
    /// <summary>
    /// Draws the tree of life. Time runs from left to right, and each row is a species. Only the rows on screen are drawn, as there can be very many.
    /// </summary>
    public class TreeCanvas : FrameworkElement
    {
        private const double ROW_HEIGHT = 20;
        private const double TOP = 24;              //room for the times
        private const double LEFT = 12;
        private const double RIGHT = 110;           //room for the bodies of those still alive
        private const double THICKEST = 15;
        private const double BODY_GAP = 8;
        private const double FADED = 0.18;
        private const double WIDTH_FOR_EACH_TIME = 110;

        private static readonly Pen s_timeLine = FrozenPen(Colours.BrushOf(0x202830), 1);
        private static readonly Brush s_timeText = Colours.BrushOf(0x8090A0);
        private static readonly Brush s_hover = Colours.BrushOf(0x1C2630);
        private static readonly Pen s_newCell = FrozenPen(Brushes.Yellow, 2);

        private IReadOnlyList<TreeOfLife.Branch> m_rows = new List<TreeOfLife.Branch>();
        private readonly HashSet<TreeOfLife.Branch> m_ancestry = new HashSet<TreeOfLife.Branch>();  //the one clicked on, and those it came from
        private long m_now = 1;
        private Rect m_visible;
        private TreeOfLife.Branch m_pointedAt;

        public event Action<TreeOfLife.Branch> PointedAt;   //null when it is at nothing
        public event Action<TreeOfLife.Branch> Clicked;

        /// <param name="selected">its line back to the first is lit up, and the rest fades. Null to show all alike</param>
        public void Show(IReadOnlyList<TreeOfLife.Branch> rows, long now, Species selected)
        {
            m_rows = rows;
            m_now = Math.Max(1, now);
            m_pointedAt = rows.FirstOrDefault(branch => branch.Species == m_pointedAt?.Species);
            m_ancestry.Clear();
            for (TreeOfLife.Branch branch = rows.FirstOrDefault(row => row.Species == selected); branch != null; branch = branch.From)
            {
                m_ancestry.Add(branch);
            }
            Height = TOP + rows.Count * ROW_HEIGHT + BODY_GAP;
            InvalidateVisual();
        }

        /// <summary>
        /// Which part of it can be seen in the window
        /// </summary>
        public void SetVisible(Rect visible)
        {
            m_visible = visible;
            InvalidateVisual();
        }

        private double XOf(long step)
        {
            return LEFT + Math.Max(1, ActualWidth - LEFT - RIGHT) * step / m_now;
        }

        private static double YOf(TreeOfLife.Branch branch)
        {
            return TOP + (branch.Row + 0.5) * ROW_HEIGHT;
        }

        protected override void OnRender(DrawingContext drawing)
        {
            drawing.DrawRectangle(Brushes.Black, null, new Rect(0, 0, ActualWidth, ActualHeight)); //also so that the mouse is noticed everywhere
            if (m_rows.Count == 0)
            {
                return;
            }
            DrawTimes(drawing, false);
            if (m_pointedAt != null)
            {
                drawing.DrawRectangle(s_hover, null, new Rect(0, YOf(m_pointedAt) - ROW_HEIGHT / 2, ActualWidth, ROW_HEIGHT));
            }
            int mostAlive = m_rows.Max(branch => branch.MostAlive);
            double top = m_visible.Top - ROW_HEIGHT;
            double bottom = m_visible.Bottom + ROW_HEIGHT;
            foreach (TreeOfLife.Branch branch in m_rows)
            {
                double y = YOf(branch);
                double yFrom = branch.From == null ? y : YOf(branch.From);
                if (y < top || yFrom > bottom) //where it came from is always above it
                {
                    continue;
                }
                bool isFaded = m_ancestry.Count > 0 && !m_ancestry.Contains(branch);
                if (isFaded)
                {
                    drawing.PushOpacity(FADED);
                }
                DrawBranch(drawing, branch, y, yFrom, mostAlive, y <= bottom);
                if (isFaded)
                {
                    drawing.Pop();
                }
            }
            drawing.DrawRectangle(Brushes.Black, null, new Rect(0, m_visible.Top, ActualWidth, TOP)); //the times stay at the top when scrolled
            DrawTimes(drawing, true);
        }

        private void DrawTimes(DrawingContext drawing, bool isText)
        {
            double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            long every = TimeBetweenLines(m_now * WIDTH_FOR_EACH_TIME / Math.Max(1, ActualWidth - LEFT - RIGHT));
            for (long step = 0; step <= m_now; step += every)
            {
                double x = XOf(step);
                if (!isText)
                {
                    drawing.DrawLine(s_timeLine, new Point(x, m_visible.Top + TOP), new Point(x, m_visible.Bottom));
                    continue;
                }
                FormattedText text = new FormattedText(step.ToString("N0", CultureInfo.CurrentCulture), CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), 11, s_timeText, pixelsPerDip);
                drawing.DrawText(text, new Point(x + 2, m_visible.Top + 4));
            }
        }

        /// <summary>
        /// The first of 1, 2, 5, 10, 20, 50... that is at least this many steps
        /// </summary>
        private static long TimeBetweenLines(double atLeast)
        {
            long ten = 1;
            while (true)
            {
                foreach (int times in new int[] { 1, 2, 5 })
                {
                    if (ten * times >= atLeast)
                    {
                        return ten * times;
                    }
                }
                ten *= 10;
            }
        }

        private void DrawBranch(DrawingContext drawing, TreeOfLife.Branch branch, double y, double yFrom, int mostAlive, bool isRowVisible)
        {
            Brush brush = Colours.BrushOf(branch.WayOfLife);
            Pen thin = FrozenPen(brush, 1);
            double branchX = XOf(branch.BranchStep);
            double startX = XOf(branch.Species.FirstStep);
            drawing.DrawLine(thin, new Point(branchX, yFrom), new Point(branchX, y));
            if (!isRowVisible)
            {
                return;
            }
            drawing.DrawLine(thin, new Point(branchX, y), new Point(startX, y)); //through any rarer species in between

            bool isAlive = branch.Alive > 0;
            double endX = XOf(isAlive ? m_now : branch.LastStep);
            List<Point> upper = new List<Point> { new Point(startX, y - 0.5) };
            foreach ((long step, int alive) in branch.History)
            {
                upper.Add(new Point(XOf(step), y - HalfThickness(alive, mostAlive)));
            }
            upper.Add(new Point(Math.Max(endX, startX + 1), y - HalfThickness(branch.Alive, mostAlive)));
            StreamGeometry shape = new StreamGeometry();
            using (StreamGeometryContext context = shape.Open())
            {
                context.BeginFigure(upper[0], true, true);
                context.PolyLineTo(upper.Skip(1).ToList(), true, false);
                context.PolyLineTo(upper.AsEnumerable().Reverse().Select(point => new Point(point.X, 2 * y - point.Y)).ToList(), true, false);
            }
            shape.Freeze();
            drawing.DrawGeometry(brush, null, shape);
            if (isAlive)
            {
                DrawBody(drawing, branch.Species.GeneticCode, new Rect(endX + BODY_GAP, y - ROW_HEIGHT / 2 + 1, RIGHT - 2 * BODY_GAP, ROW_HEIGHT - 2), false, null);
            }
        }

        /// <summary>
        /// Not in proportion, as then a few common species would leave the rest too thin to see
        /// </summary>
        private static double HalfThickness(int alive, int mostAlive)
        {
            return Math.Max(1, THICKEST * Math.Pow((double)alive / mostAlive, 0.4)) / 2;
        }

        /// <summary>
        /// Draw a whole body as large as fits, up to a limit
        /// </summary>
        /// <param name="before">if given, the cells that this one did not have are outlined, and any that have gone are hollow</param>
        public static void DrawBody(DrawingContext drawing, GeneticCode code, Rect space, bool isCentred, GeneticCode before)
        {
            const double LARGEST_CELL = 14;
            List<(CellType Type, int X, int Y)> old = before == null ? null : CellsBefore(code, before);
            List<(CellType Type, int X, int Y)> lost = new List<(CellType, int, int)>();
            if (old != null)
            {
                lost = old.FindAll(cell => !code.Cells.Any(now => now.X == cell.X && now.Y == cell.Y));
            }
            List<(int X, int Y)> all = code.Cells.Select(cell => (cell.X, cell.Y)).Concat(lost.Select(cell => (cell.X, cell.Y))).ToList();
            int left = all.Min(cell => cell.X);
            int top = all.Min(cell => cell.Y);
            int across = all.Max(cell => cell.X) - left + 1;
            int down = all.Max(cell => cell.Y) - top + 1;
            double size = Math.Min(isCentred ? LARGEST_CELL : LARGEST_CELL / 2, Math.Min(space.Width / across, space.Height / down));
            double x = space.X + (isCentred ? (space.Width - size * across) / 2 : 0);
            double y = space.Y + (space.Height - size * down) / 2;
            double gap = size >= 5 ? 1 : 0;
            foreach (GeneticCode.GrownCell cell in code.Cells)
            {
                bool isNew = old != null && !old.Contains((cell.Type, cell.X, cell.Y));
                drawing.DrawRectangle(Colours.BrushOf(cell.Type), null, SquareOf(cell.X, cell.Y));
                if (isNew)
                {
                    Rect outline = SquareOf(cell.X, cell.Y);
                    outline.Inflate(1, 1);
                    drawing.DrawRectangle(null, s_newCell, outline);
                }
            }
            foreach ((CellType type, int cellX, int cellY) in lost)
            {
                Rect outline = SquareOf(cellX, cellY);
                outline.Inflate(-1, -1);
                drawing.DrawRectangle(null, FrozenPen(Colours.BrushOf(type), 1), outline);
            }

            Rect SquareOf(int cellX, int cellY)
            {
                return new Rect(x + (cellX - left) * size, y + (cellY - top) * size, size - gap, size - gap);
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

        private static Pen FrozenPen(Brush brush, double thickness)
        {
            Pen pen = new Pen(brush, thickness);
            pen.Freeze();
            return pen;
        }

        private TreeOfLife.Branch BranchAt(Point point)
        {
            int row = (int)Math.Floor((point.Y - TOP) / ROW_HEIGHT);
            return row >= 0 && row < m_rows.Count ? m_rows[row] : null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointAt(BranchAt(e.GetPosition(this)));
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            PointAt(null);
        }

        private void PointAt(TreeOfLife.Branch branch)
        {
            if (branch != m_pointedAt)
            {
                m_pointedAt = branch;
                PointedAt?.Invoke(branch);
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Clicked?.Invoke(BranchAt(e.GetPosition(this)));
        }
    }

    /// <summary>
    /// A picture of one body
    /// </summary>
    public class BodyPicture : FrameworkElement
    {
        private GeneticCode m_code;

        /// <summary>
        /// The body that this one came from, to show what has changed. Set it before Code.
        /// </summary>
        public GeneticCode Before { get; set; }

        public GeneticCode Code
        {
            get
            {
                return m_code;
            }
            set
            {
                m_code = value;
                InvalidateVisual();
            }
        }

        protected override void OnRender(DrawingContext drawing)
        {
            drawing.DrawRectangle(Brushes.Black, null, new Rect(RenderSize));
            if (m_code != null && m_code.Cells.Count > 0 && ActualWidth > 8 && ActualHeight > 8)
            {
                TreeCanvas.DrawBody(drawing, m_code, new Rect(4, 4, ActualWidth - 8, ActualHeight - 8), true, Before);
            }
        }
    }
}
