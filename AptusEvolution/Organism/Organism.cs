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

using Evolution.World;
using System;
using System.Collections.Generic;

namespace Evolution.Replicator
{
    /// <summary>
    /// Where an organism gets its energy. Worked out from what it has really eaten, and not from its shape.
    /// </summary>
    public enum WayOfLife { Plant, Scavenger, Grazer, Hunter }

    public class Organism
    {
        private static readonly int s_waysOfLife = Enum.GetValues(typeof(WayOfLife)).Length;

        //Children are deliberately not recorded, as that would keep every organism that ever lived in memory.
        //This way, only the ancestors of living organisms are kept (and those of the last to die, for the Organism Viewer)
        public Organism Parent { get; }

        public GeneticCode GeneticCode { get; }
        public int GenerationCount { get; }
        public int MutationCount { get; }

        /// <summary>
        /// The cells it has now. It may have lost some, but its children will still grow the whole body.
        /// </summary>
        public List<Cell> Cells { get; private set; } = new List<Cell>();

        public double Energy { get; private set; }
        public int Age { get; private set; }
        public double Upkeep { get; private set; }
        public double Speed { get; private set; }

        //Where the first cell is, or would be if it has been lost
        public int X { get; private set; }
        public int Y { get; private set; }

        private readonly double m_lifeSpan;
        private double m_distanceOwed;      //builds up each step, as most organisms move less than a square a step
        private int m_stepsSinceTurn;
        private int m_headingX;
        private int m_headingY;

        private readonly double[] m_energyFrom = new double[s_waysOfLife];
        public WayOfLife WayOfLife { get; private set; }

        /// <summary>
        /// This is only for a history that was saved, to be shown in the Organism Viewer.
        /// </summary>
        public Organism(GeneticCode geneticCode, int generationCount, int mutationCount)
        {
            GeneticCode = geneticCode;
            GenerationCount = generationCount;
            MutationCount = mutationCount;
        }

        /// <summary>
        /// Without a parent, this is one of the first organisms
        /// </summary>
        public Organism(Organism parent, GeneticCode geneticCode, int x, int y, double energy)
        {
            Parent = parent;
            GeneticCode = geneticCode;
            if (parent != null)
            {
                GenerationCount = parent.GenerationCount + 1;
                MutationCount = parent.MutationCount + (geneticCode == parent.GeneticCode ? 0 : 1);
                WayOfLife = parent.WayOfLife; //until it has had a meal of its own
            }
            X = x;
            Y = y;
            Energy = energy;
            m_lifeSpan = Rules.LifeSpan * Math.Pow(geneticCode.Cells.Count, Rules.LongerLives);
            for (int index = 0; index < geneticCode.Cells.Count; index++)
            {
                Cells.Add(GrowCell(index));
            }
            BodyHasChanged();
            SetHeading(geneticCode.Movement);
        }

        private Cell GrowCell(int index)
        {
            GeneticCode.GrownCell cell = GeneticCode.Cells[index];
            return new Cell(this, index, cell.Type, X + cell.X, Y + cell.Y);
        }

        private void BodyHasChanged()
        {
            double weight = 0;
            int tails = 0;
            Upkeep = 0;
            foreach (Cell cell in Cells)
            {
                weight += Rules.Weight[(int)cell.Type];
                Upkeep += Rules.Upkeep[(int)cell.Type];
                if (cell.Type == CellType.Tail)
                {
                    tails++;
                }
            }
            if (Cells.Count > 0)
            {
                Upkeep *= Math.Pow(Cells.Count, -Rules.SizeSaving);
            }
            Speed = tails == 0 ? 0 : Math.Min(Rules.MAX_SPEED, 2 * tails / weight);
        }

        private void SetHeading(Movement movement)
        {
            if (movement == Movement.RANDOM)
            {
                movement = (Movement)Chance.Next(0, 4); //any of the four directions
            }
            m_headingX = movement == Movement.RIGHT ? 1 : movement == Movement.LEFT ? -1 : 0;
            m_headingY = movement == Movement.DOWN ? 1 : movement == Movement.UP ? -1 : 0; //the top of the world is row 0
        }

        /// <summary>
        /// Grow a step older, and move if it can
        /// </summary>
        public void Move(int worldWidth, int worldHeight)
        {
            Age++;
            if (Speed == 0 || GeneticCode.Movement == Movement.NONE)
            {
                return;
            }
            if (GeneticCode.Movement == Movement.RANDOM && ++m_stepsSinceTurn >= GeneticCode.TurnSteps)
            {
                m_stepsSinceTurn = 0;
                SetHeading(Movement.RANDOM);
            }
            for (m_distanceOwed += Speed; m_distanceOwed >= 1; m_distanceOwed--)
            {
                if (WouldLeaveWorld(worldWidth, worldHeight))
                {
                    m_headingX = -m_headingX;
                    m_headingY = -m_headingY;
                    continue;
                }
                X += m_headingX;
                Y += m_headingY;
                foreach (Cell cell in Cells)
                {
                    cell.X += m_headingX;
                    cell.Y += m_headingY;
                }
            }
        }

        private bool WouldLeaveWorld(int worldWidth, int worldHeight)
        {
            foreach (Cell cell in Cells)
            {
                int x = cell.X + m_headingX;
                int y = cell.Y + m_headingY;
                if (x <= 0 || y <= 0 || x >= worldWidth || y >= worldHeight)
                {
                    return true;
                }
            }
            return false;
        }

        public void Gain(double energy, WayOfLife from)
        {
            Energy += energy;
            m_energyFrom[(int)from] += energy;
            if (from != WayOfLife && m_energyFrom[(int)from] > m_energyFrom[(int)WayOfLife])
            {
                WayOfLife = from;
            }
        }

        public void Spend(double energy)
        {
            Energy -= energy;
        }

        /// <summary>
        /// A cell has been destroyed. Returns the energy that was in it, which the organism no longer has.
        /// </summary>
        public double LoseCell(Cell cell)
        {
            double energy = EnergyInCell;
            Spend(energy - Rules.DeadCellEnergy);
            cell.IsDestroyed = true;
            Cells.Remove(cell);
            BodyHasChanged();
            return energy;
        }

        /// <summary>
        /// The energy in each of its cells: what the cell itself is worth as food, and its share of what the organism has stored
        /// </summary>
        public double EnergyInCell
        {
            get
            {
                return Rules.DeadCellEnergy + (Rules.BodiesHoldEnergy ? Math.Max(0, Energy) / Cells.Count : 0);
            }
        }

        public bool IsWounded
        {
            get
            {
                return Cells.Count < GeneticCode.Cells.Count;
            }
        }

        /// <summary>
        /// The next lost cell that it can afford to grow again, or null. It keeps as much energy as the cell costs, so as not to starve.
        /// </summary>
        public Cell NextCellToHeal()
        {
            for (int index = 0; index < GeneticCode.Cells.Count; index++)
            {
                if (!Cells.Exists(cell => cell.Index == index))
                {
                    return Energy >= Rules.GrowCost[(int)GeneticCode.Cells[index].Type] * 2 ? GrowCell(index) : null;
                }
            }
            return null;
        }

        public void Heal(Cell cell)
        {
            Spend(Rules.GrowCost[(int)cell.Type]);
            Cells.Add(cell);
            BodyHasChanged();
        }

        /// <summary>
        /// Its cells are no longer needed once it is dead, though it may be kept as an ancestor
        /// </summary>
        public void Die()
        {
            Cells = new List<Cell>();
        }

        public bool IsDead
        {
            get
            {
                return Energy <= 0 || Age >= m_lifeSpan || Cells.Count == 0;
            }
        }

        /// <summary>
        /// It needs twice what its body costs: once to grow a child, and as much again to share with it
        /// </summary>
        public bool CanReplicate
        {
            get
            {
                return Energy >= GeneticCode.GrowCost * 2;
            }
        }

        /// <summary>
        /// A parent and its own child do no harm to each other
        /// </summary>
        public bool IsCloseFamily(Organism other)
        {
            return Parent == other || other.Parent == this;
        }
    }
}
