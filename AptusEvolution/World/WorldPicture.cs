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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace Evolution.World
{
    /// <summary>
    /// Where everything is at one moment, so that the window can draw it while the world carries on
    /// </summary>
    public class WorldPicture
    {
        public readonly record struct OrganismShape(Organism Organism, int X, int Y, int Facing, ulong Grown, bool IsSwimmer, int Age, int FirstCell, int CellCount);
        public readonly record struct CellShape(int X, int Y, CellType Type);
        public readonly record struct FoodShape(int X, int Y, int Look);

        public int Width { get; private set; }      //0 if there is no world
        public int Height { get; private set; }
        public long Step { get; private set; }
        public Terrain Terrain { get; private set; }
        public List<OrganismShape> Organisms { get; } = new List<OrganismShape>();
        public List<CellShape> Cells { get; } = new List<CellShape>();     //those of each organism are together
        public List<FoodShape> Foods { get; } = new List<FoodShape>();

        public void Take(Environment world)
        {
            Width = world.Width;
            Height = world.Height;
            Step = world.CurrentStep;
            Terrain = world.Terrain;
            Organisms.Clear();
            Cells.Clear();
            Foods.Clear();
            foreach (Food food in world.Foods)
            {
                Foods.Add(new FoodShape(food.X, food.Y, food.GetHashCode()));
            }
            foreach (Organism organism in world.Organisms)
            {
                int first = Cells.Count;
                ulong grown = 0;
                foreach (Cell cell in organism.Cells)
                {
                    grown |= 1UL << cell.Index;
                    Cells.Add(new CellShape(cell.X, cell.Y, cell.Type));
                }
                Organisms.Add(new OrganismShape(organism, organism.X, organism.Y, organism.Facing, grown, organism.Speed > 0, organism.Age, first, organism.Cells.Count));
            }
        }
    }

    /// <summary>
    /// Hands the newest picture from the world to the window. Neither ever waits for the other, and the pictures are used again and again.
    /// </summary>
    public class PictureExchange
    {
        private readonly ConcurrentBag<WorldPicture> m_spare = new ConcurrentBag<WorldPicture>();
        private WorldPicture m_newest;  //null once the window has it

        public void Show(Environment world)
        {
            if (!m_spare.TryTake(out WorldPicture picture))
            {
                picture = new WorldPicture();
            }
            picture.Take(world);
            Replace(picture);
        }

        /// <summary>
        /// Show that there is no world
        /// </summary>
        public void Clear()
        {
            m_spare.Clear(); //as they would keep the old world's organisms in memory
            Replace(new WorldPicture());
        }

        private void Replace(WorldPicture picture)
        {
            WorldPicture unseen = Interlocked.Exchange(ref m_newest, picture);
            if (unseen != null)
            {
                m_spare.Add(unseen);
            }
        }

        /// <summary>
        /// The newest picture, if there is one that has not been seen. The one given back may then be painted over.
        /// </summary>
        public bool TryTake(ref WorldPicture picture)
        {
            WorldPicture newest = Interlocked.Exchange(ref m_newest, null);
            if (newest == null)
            {
                return false;
            }
            if (picture != null && newest.Width > 0)
            {
                m_spare.Add(picture);
            }
            picture = newest;
            return true;
        }
    }
}
