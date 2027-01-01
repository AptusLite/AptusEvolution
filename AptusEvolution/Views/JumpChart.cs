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
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Evolution
{
    /// <summary>
    /// How many lived in each way during a jump. Each way has a strip with its own scale, as there are often far more plants than all else.
    /// Point at it to read the numbers at any moment.
    /// </summary>
    public class JumpChart : FrameworkElement
    {
        private const double STRIP = 40;
        private const double GAP = 8;           //above each line, so that the strips stay apart
        private const double NAMES = 104;       //width
        private const double NUMBERS = 96;
        private const double FOOT = 20;

        private static readonly WayOfLife[] s_ways = Enum.GetValues<WayOfLife>();
        private static readonly Brush s_text = Colours.BrushOf(0xF2F7F5);
        private static readonly Brush s_quiet = Colours.BrushOf(0x9DB8BD);
        private static readonly Pen s_base = Colours.PenOf(0x1E4250, 1);
        private static readonly Pen s_pointer = Colours.PenOf(0x9DB8BD, 1);

        private Jump m_jump;
        private Jump.Moment[] m_moments = new Jump.Moment[0];
        private double? m_pointedAt;

        public JumpChart()
        {
            Height = STRIP * s_ways.Length + FOOT;
            MouseMove += (sender, e) => PointAt(e.GetPosition(this).X);
            MouseLeave += (sender, e) => PointAt(null);
        }

        public void Show(Jump jump)
        {
            Jump.Moment[] moments = jump?.Moments ?? new Jump.Moment[0];
            if (jump != m_jump || moments.Length != m_moments.Length)
            {
                m_jump = jump;
                m_moments = moments;
                InvalidateVisual();
            }
        }

        private void PointAt(double? x)
        {
            m_pointedAt = x;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawing)
        {
            drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); //so that the mouse can be anywhere on it
            double width = ActualWidth - NAMES - NUMBERS;
            if (m_moments.Length == 0 || width <= 0)
            {
                return;
            }
            long first = m_moments[0].Step;
            long steps = m_jump.IsOver ? Math.Max(1, m_moments[^1].Step - first) : m_jump.Steps; //it fills up from the left
            double AcrossTo(long step) => NAMES + width * (step - first) / steps;

            Jump.Moment shown = m_moments[^1];
            bool isPointing = m_pointedAt >= NAMES && m_pointedAt <= NAMES + width;
            if (isPointing)
            {
                shown = m_moments.MinBy(moment => Math.Abs(AcrossTo(moment.Step) - m_pointedAt.Value));
            }
            for (int way = 0; way < s_ways.Length; way++)
            {
                double bottom = STRIP * (way + 1);
                Brush brush = Colours.BrushOf(s_ways[way]);
                int most = Math.Max(1, m_moments.Max(moment => moment.Alive[way]));
                Point At(Jump.Moment moment) => new Point(AcrossTo(moment.Step), bottom - (STRIP - GAP) * moment.Alive[way] / most);

                drawing.DrawLine(s_base, new Point(NAMES, bottom), new Point(NAMES + width, bottom));
                StreamGeometry line = new StreamGeometry();
                using (StreamGeometryContext context = line.Open())
                {
                    context.BeginFigure(At(m_moments[0]), false, false);
                    context.PolyLineTo(m_moments.Skip(1).Select(At).ToList(), true, true);
                }
                line.Freeze();
                drawing.DrawGeometry(null, new Pen(brush, 2) { LineJoin = PenLineJoin.Round }, line);
                drawing.DrawEllipse(brush, null, At(shown), 4, 4);

                drawing.DrawEllipse(brush, null, new Point(4, bottom - 12), 4, 4);
                Write(drawing, s_ways[way] + "s", 12.5, s_text, 16, bottom - 21);
                Write(drawing, $"{shown.Alive[way]:N0}", 14, s_text, NAMES + width + 14, bottom - 31);
                Write(drawing, $"most {most:N0}", 10.5, s_quiet, NAMES + width + 14, bottom - 14);
            }
            double foot = STRIP * s_ways.Length;
            if (isPointing)
            {
                double x = AcrossTo(shown.Step);
                drawing.DrawLine(s_pointer, new Point(x, 0), new Point(x, foot));
                FormattedText text = Text($"step {shown.Step:N0}", 11, s_text);
                drawing.DrawText(text, new Point(Math.Clamp(x - text.Width / 2, NAMES, NAMES + width - text.Width), foot + 4));
            }
            else
            {
                Write(drawing, $"step {first:N0}", 11, s_quiet, NAMES, foot + 4);
                FormattedText end = Text($"{first + steps:N0}", 11, s_quiet);
                drawing.DrawText(end, new Point(NAMES + width - end.Width, foot + 4));
            }
        }

        private void Write(DrawingContext drawing, string text, double size, Brush brush, double x, double y)
        {
            drawing.DrawText(Text(text, size, brush), new Point(x, y));
        }

        private FormattedText Text(string text, double size, Brush brush)
        {
            return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }
    }
}
