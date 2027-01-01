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
        //In the order of CellType:                       Leaf      Mouth     Tail      Spike     Shell     Eye       Plain
        private static readonly int[] s_cells = {         0x35D04A, 0xFF9A1F, 0x4A8CFF, 0xFFFFFF, 0x9AA0A8, 0xFF50E0, 0x00FFFF };
        public const int FOOD = 0xB01818;

        //In the order of WayOfLife:                      Plant     Scavenger Grazer    Hunter
        private static readonly int[] s_waysOfLife = {    0x35D04A, 0xE04848, 0xFF9A1F, 0xFFFFFF };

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
    }
}
