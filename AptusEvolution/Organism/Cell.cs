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

namespace Evolution.Replicator
{
    /// <summary>
    /// One living cell, which takes up one square of the world
    /// </summary>
    public class Cell
    {
        public readonly Organism Owner;
        public readonly CellType Type;
        public readonly int Index;      //which cell of the genetic code this is
        public int X;
        public int Y;

        public bool IsDestroyed;
        public long DigestingUntil;     //the step at which a mouth can next eat

        //Used by the environment to find the cells in a square, and the leaves in a column
        internal Cell NextInSquare;
        internal Cell NextLeafBelow;

        public Cell(Organism owner, int index, CellType type, int x, int y)
        {
            Owner = owner;
            Index = index;
            Type = type;
            X = x;
            Y = y;
        }
    }
}
