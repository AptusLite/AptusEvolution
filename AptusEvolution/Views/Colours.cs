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
using System.Windows.Media;

namespace Evolution
{
    /// <summary>
    /// The colour of each type of cell, of food, and of each way of life
    /// </summary>
    public static class Colours
    {
        //In the order of CellType:                       Leaf      Mouth     Tail      Spike     Shell     Eye       Plain     Gill
        private static readonly int[] s_cells = {         0x6FBF4B, 0xF0A08A, 0x8FA6E8, 0xF4EBD6, 0x8C8478, 0xFDFDF6, 0x5FC9CF, 0xE03A52 };
        public const int FOOD = 0xB27650;

        //In the order of WayOfLife:                      Plant     Scavenger Grazer    Hunter    Ventling
        private static readonly int[] s_waysOfLife = {    0x7CC35A, 0xD9705F, 0xE6A04B, 0xF4EBD6, 0x9B7BF0 };

        /// <summary>
        /// When a cell is too small to draw as more than a dot, it has the colour of its skin as well
        /// </summary>
        public static int FromAfar(CellType type)
        {
            return type == CellType.Mouth ? 0xDB8672 : Of(type);
        }

        public static int Of(CellType type)
        {
            return s_cells[(int)type];
        }

        public static Brush BrushOf(CellType type)
        {
            return BrushOf(Of(type));
        }

        public static Brush BrushOf(WayOfLife wayOfLife)
        {
            return BrushOf(s_waysOfLife[(int)wayOfLife]);
        }

        public static Brush BrushOf(int colour)
        {
            SolidColorBrush brush = new SolidColorBrush(Color.FromRgb((byte)(colour >> 16), (byte)(colour >> 8), (byte)colour));
            brush.Freeze();
            return brush;
        }

        public static Pen PenOf(int colour, double thickness)
        {
            Pen pen = new Pen(BrushOf(colour), thickness);
            pen.Freeze();
            return pen;
        }
    }
}
