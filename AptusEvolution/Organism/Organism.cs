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
using System.Linq;

namespace Evolution.Replicator
{
    /// <summary>
    /// Where an organism gets its energy. Worked out from what it has really eaten, and not from its shape.
    /// </summary>
    public enum WayOfLife { Plant, Scavenger, Grazer, Hunter, Ventling }

    public class Organism
    {
        private static readonly int s_waysOfLife = Enum.GetValues(typeof(WayOfLife)).Length;

        //Children are deliberately not recorded, as that would keep every organism that ever lived in memory.
        //This way, only the ancestors of living organisms are kept (and those of the last to die, for the Organism Viewer)
        public Organism Parent { get; }

        public Species Species { get; set; }    //set by the tree of life when it is born

        public GeneticCode GeneticCode { get; }
        public int GenerationCount { get; }
        public int MutationCount { get; }

        /// <summary>
        /// The cells it has now. It may have lost some, but its children will still grow the whole body.
        /// </summary>
        public List<Cell> Cells { get; private set; } = new List<Cell>();

        public double Energy { get; private set; }
        public int Age { get; private set; }

        /// <summary>
        /// How much energy it gives each child, as a share of what the child's first cells cost. With more, it has to wait longer before it can breed.
        /// </summary>
        public double Care { get; } = Rules.FirstCare;

        public double Upkeep { get; private set; }
        public double Speed { get; private set; }

        /// <summary>
        /// One of its eyes, or null if it has none. One is enough to see with.
        /// </summary>
        public Cell Eye { get; private set; }

        /// <summary>
        /// Quarter turns to the right from facing up
        /// </summary>
        public int Facing
        {
            get
            {
                return m_facing;
            }
        }

        //Where the first cell is, or would be if it has been lost
        public int X { get; private set; }
        public int Y { get; private set; }

        private readonly double m_lifeSpan;
        private double m_distanceOwed;      //builds up each step, as most organisms move less than a square a step
        private int m_stepsSinceTurn;
        private double m_turnOwed;          //likewise, in quarter turns to the right
        private double m_turnEachSquare;    //how much a lopsided body veers
        private bool m_hasSetOff;

        //Quarter turns to the right from facing up, which is how the body is laid out in the genetic code. It swims the way it faces
        private int m_facing;
        private bool m_isReacting;

        private int m_nextToGrow;   //the first cell of the genetic code that it does not have

        //How far a turning body can be moved to fit beside rock, trying the smallest first
        private static readonly (int Across, int Down)[] s_nudges = { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2), (3, 0), (-3, 0), (0, 3), (0, -3) };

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
        /// <param name="care">if not given, the same as its parent's</param>
        public Organism(Organism parent, GeneticCode geneticCode, int x, int y, double energy, double? care = null)
        {
            Parent = parent;
            GeneticCode = geneticCode;
            if (parent != null)
            {
                GenerationCount = parent.GenerationCount + 1;
                MutationCount = parent.MutationCount + (geneticCode == parent.GeneticCode ? 0 : 1);
                WayOfLife = parent.WayOfLife; //until it has had a meal of its own
                Care = care ?? parent.Care;
            }
            X = x;
            Y = y;
            Energy = energy;
            m_lifeSpan = Rules.LifeSpan * Math.Pow(geneticCode.Cells.Count, Rules.LongerLives);
            int cellsAtStart = parent == null ? geneticCode.Cells.Count : Math.Min(geneticCode.Cells.Count, Rules.BirthCells);
            for (int index = 0; index < cellsAtStart; index++)
            {
                Cells.Add(GrowCell(index));
            }
            BodyHasChanged();
        }

        private Cell GrowCell(int index)
        {
            GeneticCode.GrownCell cell = GeneticCode.Cells[index];
            (int across, int down) = Turned(cell.X, cell.Y);
            return new Cell(this, index, cell.Type, X + across, Y + down);
        }

        private void BodyHasChanged()
        {
            double weight = 0;
            int tails = 0;
            Upkeep = 0;
            Eye = null;
            foreach (Cell cell in Cells)
            {
                weight += Rules.Weight[(int)cell.Type];
                Upkeep += Rules.Upkeep[(int)cell.Type];
                if (cell.Type == CellType.Tail)
                {
                    tails++;
                }
                else if (cell.Type == CellType.Eye)
                {
                    Eye ??= cell;
                }
            }
            if (Cells.Count > 0)
            {
                Upkeep *= Math.Pow(Cells.Count, -Rules.SizeSaving);
            }
            m_nextToGrow = 0;
            while (HasCell(m_nextToGrow))
            {
                m_nextToGrow++;
            }
            Speed = 0;
            m_turnEachSquare = 0;
            if (tails > 0)
            {
                UseTails(weight);
            }
        }

        /// <summary>
        /// Work out how well it swims. A tail needs clear water behind it, and a push that is off centre is partly wasted on turning the body.
        /// </summary>
        private void UseTails(double weight)
        {
            List<GeneticCode.GrownCell> body = Cells.ConvertAll(cell => GeneticCode.Cells[cell.Index]);
            List<GeneticCode.GrownCell> tails = body.FindAll(tail => tail.Type == CellType.Tail &&
                !body.Exists(cell => cell.X == tail.X && cell.Y > tail.Y && cell.Type != CellType.Tail));
            if (tails.Count == 0)
            {
                return;
            }
            int width = body.Select(cell => cell.X).Distinct().Count();
            double centre = body.Sum(cell => cell.X * Rules.Weight[(int)cell.Type]) / weight;
            double offCentre = tails.Average(tail => tail.X) - centre;
            double resistance = weight * Rules.WeightResistance + width * Rules.WaterResistance;
            Speed = Math.Min(Rules.MAX_SPEED, 2 * tails.Count / resistance / (1 + Rules.OffCentreWaste * Math.Abs(offCentre)));
            m_turnEachSquare = -Rules.OffCentreTurning * offCentre; //pushing on the right turns it to the left
        }

        /// <summary>
        /// Where a cell is from the first one, for the way the body is facing
        /// </summary>
        private (int Across, int Down) Turned(int across, int down)
        {
            switch (m_facing)
            {
                case 1: return (-down, across);
                case 2: return (-across, -down);
                case 3: return (down, -across);
                default: return (across, down);
            }
        }

        /// <summary>
        /// Swing the whole body round its first cell. Near the edge of the world or rock, it is nudged clear. If there is no room, it does not turn.
        /// </summary>
        private bool Face(int facing, Terrain terrain)
        {
            (int wasFacing, int wasX, int wasY) = (m_facing, X, Y);
            m_facing = facing & 3;
            PlaceCells();
            int left = Cells.Min(cell => cell.X);
            int right = Cells.Max(cell => cell.X);
            int top = Cells.Min(cell => cell.Y);
            int bottom = Cells.Max(cell => cell.Y);
            Shift(left < 1 ? 1 - left : Math.Min(0, terrain.Width - 1 - right), top < 1 ? 1 - top : Math.Min(0, terrain.Height - 1 - bottom));
            foreach ((int across, int down) in s_nudges)
            {
                Shift(across, down);
                if (Cells.TrueForAll(cell => terrain.IsOpen(cell.X, cell.Y)) && terrain.IsClearBetween(wasX, wasY, X, Y))
                {
                    return true;
                }
                Shift(-across, -down);
            }
            (m_facing, X, Y) = (wasFacing, wasX, wasY);
            PlaceCells();
            return false;
        }

        /// <summary>
        /// Lay out the cells around the first one, going by the way it faces
        /// </summary>
        private void PlaceCells()
        {
            foreach (Cell cell in Cells)
            {
                GeneticCode.GrownCell own = GeneticCode.Cells[cell.Index];
                (int across, int down) = Turned(own.X, own.Y);
                cell.X = X + across;
                cell.Y = Y + down;
            }
        }

        private void Shift(int across, int down)
        {
            X += across;
            Y += down;
            foreach (Cell cell in Cells)
            {
                cell.X += across;
                cell.Y += down;
            }
        }

        private void SetOff(Terrain terrain)
        {
            m_hasSetOff = true;
            m_stepsSinceTurn = 0;
            switch (GeneticCode.Movement)
            {
                case Movement.UP: Face(0, terrain); break;
                case Movement.RIGHT: Face(1, terrain); break;
                case Movement.DOWN: Face(2, terrain); break;
                case Movement.LEFT: Face(3, terrain); break;
                case Movement.RANDOM: Face(Chance.Next(0, 4), terrain); break;
            }
        }

        /// <summary>
        /// Grow a step older, and swim if it can
        /// </summary>
        public void Move(Terrain terrain)
        {
            Age++;
            if (Speed == 0 || (GeneticCode.Movement == Movement.NONE && !m_isReacting))
            {
                return;
            }
            bool isTimeToTurn = GeneticCode.Movement == Movement.RANDOM && ++m_stepsSinceTurn >= GeneticCode.TurnSteps;
            if (isTimeToTurn || !m_hasSetOff)
            {
                SetOff(terrain);
            }
            for (m_distanceOwed += Speed; m_distanceOwed >= 1; m_distanceOwed--)
            {
                if (IsBlocked(terrain))
                {
                    _ = Face(m_facing + 2, terrain) || Face(m_facing + 1, terrain) || Face(m_facing + 3, terrain); //back, or else aside
                    continue;
                }
                (int across, int down) = Ahead;
                Shift(across, down);
                m_turnOwed += m_turnEachSquare;
                if (Math.Abs(m_turnOwed) >= 1)
                {
                    int turn = Math.Sign(m_turnOwed);
                    m_turnOwed -= turn;
                    Face(m_facing + turn, terrain);
                }
            }
        }

        private (int Across, int Down) Ahead
        {
            get
            {
                return Turned(0, -1);
            }
        }

        public bool CanSeeAndMove
        {
            get
            {
                return Eye != null && Speed > 0;
            }
        }

        /// <summary>
        /// Turn towards something. It is this many squares away across and down, and turning away from it means the opposite of both.
        /// </summary>
        public void React(int across, int down, Terrain terrain)
        {
            m_isReacting = true;
            m_hasSetOff = true;
            m_stepsSinceTurn = 0;
            if (across == 0 && down == 0)
            {
                return; //already there, so carry on
            }
            bool isAcrossFirst = Math.Abs(across) >= Math.Abs(down);
            if (!TryFacing(isAcrossFirst ? across : 0, isAcrossFirst ? 0 : down, terrain) &&
                !TryFacing(isAcrossFirst ? 0 : across, isAcrossFirst ? down : 0, terrain))
            {
                int side = Chance.Next(0, 2) == 0 ? -1 : 1; //up against the edge or rock, so slip along it
                TryFacing(isAcrossFirst ? 0 : side, isAcrossFirst ? side : 0, terrain);
            }
        }

        /// <summary>
        /// Returns false if this is no direction at all, or the edge of the world or rock is in the way
        /// </summary>
        private bool TryFacing(int across, int down, Terrain terrain)
        {
            if (across == 0 && down == 0)
            {
                return false;
            }
            int facing = across > 0 ? 1 : across < 0 ? 3 : down > 0 ? 2 : 0;
            if (facing != m_facing)
            {
                m_turnOwed = 0;
                if (!Face(facing, terrain))
                {
                    return false;
                }
            }
            return !IsBlocked(terrain);
        }

        /// <summary>
        /// There is nothing in sight to react to, so carry on the same way, and wander as usual. For one that does not move by itself, that means to lie in wait.
        /// </summary>
        public void StopReacting()
        {
            m_isReacting = false;
        }

        private bool IsBlocked(Terrain terrain)
        {
            (int across, int down) = Ahead;
            foreach (Cell cell in Cells)
            {
                int x = cell.X + across;
                int y = cell.Y + down;
                if (!terrain.IsOpen(x, y))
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

        /// <summary>
        /// Whether it has its whole body. The young have yet to grow theirs, and the wounded have to grow some of it again.
        /// </summary>
        public bool IsWhole
        {
            get
            {
                return Cells.Count == GeneticCode.CellCount;
            }
        }

        /// <summary>
        /// The next missing cell, if it can afford to grow it, or null. It keeps as much energy as the cell costs, so as not to starve.
        /// </summary>
        public Cell NextCellToGrow()
        {
            return m_nextToGrow < GeneticCode.CellCount && Energy >= Rules.GrowCost[(int)GeneticCode.Cells[m_nextToGrow].Type] * 2 ? GrowCell(m_nextToGrow) : null;
        }

        private bool HasCell(int index)
        {
            foreach (Cell cell in Cells)
            {
                if (cell.Index == index)
                {
                    return true;
                }
            }
            return false;
        }

        public void Grow(Cell cell)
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
        /// It must be whole, and have enough to grow the first cells of a child, to care for it, and to live on itself
        /// </summary>
        public bool CanReplicate
        {
            get
            {
                return IsWhole && Energy >= GeneticCode.BirthCost * (1 + Care + Rules.KeptAfterBirth);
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
