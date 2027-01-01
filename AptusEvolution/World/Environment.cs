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
using System.Configuration;
using System.Linq;
using System.Runtime.InteropServices;

namespace Evolution.World
{
    public class Environment
    {
        //Default values derived from app.config
        private static readonly int s_border = Convert.ToInt16(ConfigurationManager.AppSettings["PetriDishBorderThickness"]);
        private static int s_worldWidth = Convert.ToInt16(ConfigurationManager.AppSettings["WorldWidth"]) - s_border * 2;
        private static int s_worldHeight = Convert.ToInt16(ConfigurationManager.AppSettings["WorldHeight"]) - s_border * 2;
        public static int FoodRate { get; set; } = Convert.ToInt16(ConfigurationManager.AppSettings["FoodRatePerStep"]);
        public static int DefaultOrganismAmtAtStart { get; set; } = Convert.ToInt16(ConfigurationManager.AppSettings["OrangismAmtWhenRun"]);
        public static int DefaultFoodAmtAtStart { get; set; } = Convert.ToInt16(ConfigurationManager.AppSettings["FoodAmtWhenRun"]);
        public static bool AllowMutation { get; set; } = Convert.ToBoolean(ConfigurationManager.AppSettings["MutationAllowed"]);

        /// <summary>
        /// Whether the next world will have rock in it, or only open water
        /// </summary>
        public static bool HasRock { get; set; } = Convert.ToBoolean(ConfigurationManager.AppSettings["RockInWorld"] ?? "true");

        /// <summary>
        /// Whether the next world will have vents in its sea floor
        /// </summary>
        public static bool HasVents { get; set; } = Convert.ToBoolean(ConfigurationManager.AppSettings["VentsInWorld"] ?? "true");

        //Life begins as a single leaf. It would wander if it had a tail, so that growing one is useful straight away
        public static string FirstLife { get; set; } = "L";
        private const int FIRST_TURN_STEPS = 120;
        public static int FirstMutationPercent { get; set; } = 20;
        public static string FirstReactions { get; set; } = "F+";    //does nothing without an eye, but makes the first eye worth having

        private const int MIN_WORLD_SIZE = 20;
        private const int TRIES_TO_PLACE_CHILD = 10;

        public static Organism LastOrganismToDie { get; set; }

        /// <summary>
        /// The seed of this run. The same seed, with the same settings, gives the same history.
        /// </summary>
        public int Seed { get; }

        /// <summary>
        /// Steps taken so far
        /// </summary>
        public long CurrentStep { get; private set; }

        //Cells and food can be in rows and columns from 1 to one less than these
        public int Width { get; }
        public int Height { get; }

        public Terrain Terrain { get; }

        //The world as squares. The arrays have a spare row and column at each edge, so that every neighbour of a cell exists
        private readonly int m_stride;
        private readonly int[] m_reach;                 //a cell's own square, and the four beside it
        private readonly Cell[] m_cellsAt;              //the first cell in each square. Others follow by NextInSquare
        private readonly Food[] m_foodAt;

        //What might be in each square. Most squares hold nothing, and looking here first is much quicker, as this is small enough to stay close at hand
        private readonly byte[] m_mayHold;
        private const byte FOOD = 1;
        private const byte CELL = 2;
        private const byte SOFT = 4;    //a leaf or a gill, which mouths can bite
        private readonly List<int> m_squaresUsed = new List<int>();     //by cells, in this step

        //The cells that do something in this step, in the order of their organisms
        private readonly List<Cell> m_spikes = new List<Cell>();
        private readonly List<Cell> m_mouths = new List<Cell>();
        private readonly List<InColumn> m_leaves = new List<InColumn>();
        private readonly List<InColumn> m_gills = new List<InColumn>();     //only those in warm water
        private readonly int[] m_firstInColumn;         //its place in the list of leaves or gills, or NONE. Others follow by Next
        private const int NONE = -1;

        private struct InColumn
        {
            public Cell Cell;
            public int X;
            public int Order;       //the lowest takes its share first
            public int Next;
        }

        private readonly double[] m_lightAtRow;
        private readonly List<(int Across, int Down)> m_inSight = new List<(int, int)>();   //every square an eye can see, nearest first

        private List<Organism> m_organisms = new List<Organism>();
        private readonly List<(Cell Cell, Cell Spike)> m_spiked = new List<(Cell, Cell)>();
        private readonly PriorityQueue<Food, long> m_foodByExpiry = new PriorityQueue<Food, long>();
        private readonly List<Food> m_foods = new List<Food>(); //may include some that has gone, until it next sinks

        public TreeOfLife Tree { get; } = new TreeOfLife();

        public int FoodCount { get; private set; }
        public int HighestGenerationCount { get; private set; }

        public Environment() : this(Random.Shared.Next()) {}

        public Environment(int seed)
        {
            Seed = seed;
            Chance.Restart(seed);

            Width = Math.Max(MIN_WORLD_SIZE, s_worldWidth);
            Height = Math.Max(MIN_WORLD_SIZE, s_worldHeight);
            m_stride = Width + 1;
            Terrain = new Terrain(Width, Height, HasRock, seed, HasVents);
            GeneticCode.CanGrowGills = HasVents;
            m_reach = new int[] { 0, -1, 1, -m_stride, m_stride };
            m_cellsAt = new Cell[m_stride * (Height + 1)];
            m_foodAt = new Food[m_cellsAt.Length];
            m_mayHold = new byte[m_cellsAt.Length];
            m_firstInColumn = new int[m_stride];
            m_lightAtRow = new double[Height];
            for (int y = 0; y < Height; y++)
            {
                m_lightAtRow[y] = Rules.LightAt(y);
            }
            for (int distance = 0; distance <= Rules.Sight; distance++)
            {
                for (int across = -distance; across <= distance; across++)
                {
                    int down = distance - Math.Abs(across);
                    m_inSight.Add((across, down));
                    if (down != 0)
                    {
                        m_inSight.Add((across, -down));
                    }
                }
            }
        }

        public void PopulateDefaultNumbersOfOrganismsAndFoodAtStart()
        {
            GeneticCode code = new GeneticCode(FirstLife, Movement.RANDOM, FIRST_TURN_STEPS, FirstMutationPercent, new Reactions(FirstReactions));
            for (int i = 0; i < DefaultOrganismAmtAtStart; i++)
            {
                int x, y;
                do //near the surface, where there is light
                {
                    x = Chance.Next(1, Width);
                    y = Chance.Next(1, Height / 4);
                }
                while (!Terrain.IsOpen(x, y) || !Terrain.IsLit(x, y));
                AddOrganism(new Organism(null, code, x, y, code.GrowCost));
            }
            for (int i = 0; i < DefaultFoodAmtAtStart; i++)
            {
                DropFood();
            }
        }

        public void AddOrganism(Organism organism)
        {
            m_organisms.Add(organism);
            Tree.Born(organism, CurrentStep);
            HighestGenerationCount = Math.Max(HighestGenerationCount, organism.GenerationCount);
        }

        /// <summary>
        /// Take every organism through one step. They go one at a time and in order, as otherwise each run would be different.
        /// </summary>
        public void Step()
        {
            if (CurrentStep % Rules.StepsBetweenFoodDrops == 0)
            {
                for (int i = 0; i < FoodRate; i++)
                {
                    DropFood();
                }
            }
            CurrentStep++;
            ExpireFood();
            if (Rules.FoodSinksEvery > 0 && CurrentStep % Rules.FoodSinksEvery == 0)
            {
                SinkFood();
            }

            foreach (Organism organism in m_organisms)
            {
                organism.Move(Terrain);
            }
            PlaceCells();
            ShineLight();
            WarmGills();
            UseSpikes();
            UseMouths();
            if (CurrentStep % Rules.LookEvery == 0)
            {
                LookAndReact();
            }
            LiveDieAndReplicate();
            Tree.Record(CurrentStep);
            ClearCells();
        }

        private int SquareOf(Cell cell)
        {
            return cell.Y * m_stride + cell.X;
        }

        private static bool IsSoft(Cell cell)
        {
            return cell.Type == CellType.Leaf || cell.Type == CellType.Gill;
        }

        private void PlaceCell(Cell cell)
        {
            int square = SquareOf(cell);
            cell.NextInSquare = m_cellsAt[square];
            m_cellsAt[square] = cell;
            if (cell.NextInSquare == null)
            {
                m_squaresUsed.Add(square);
            }
            m_mayHold[square] |= IsSoft(cell) ? (byte)(CELL | SOFT) : CELL;
        }

        /// <summary>
        /// Put every cell in its square, and sort out which of them have something to do
        /// </summary>
        private void PlaceCells()
        {
            m_spikes.Clear();
            m_mouths.Clear();
            m_leaves.Clear();
            m_gills.Clear();
            foreach (Organism organism in m_organisms)
            {
                foreach (Cell cell in CollectionsMarshal.AsSpan(organism.Cells))
                {
                    PlaceCell(cell);
                    switch (cell.Type)
                    {
                        case CellType.Leaf: m_leaves.Add(new InColumn { Cell = cell, X = cell.X, Order = cell.Y }); break;
                        case CellType.Gill when Terrain.WarmthAt(cell.X, cell.Y) > 0: m_gills.Add(new InColumn { Cell = cell, X = cell.X, Order = -cell.Y }); break;
                        case CellType.Mouth: m_mouths.Add(cell); break;
                        case CellType.Spike: m_spikes.Add(cell); break;
                    }
                }
            }
        }

        private void ClearCells()
        {
            foreach (int square in m_squaresUsed)
            {
                m_cellsAt[square] = null;
                m_mayHold[square] &= FOOD;
            }
            m_squaresUsed.Clear();
        }

        /// <summary>
        /// Link up the leaves or gills in each column, in the order that they take their share
        /// </summary>
        private void SortIntoColumns(Span<InColumn> cells)
        {
            Array.Fill(m_firstInColumn, NONE);
            for (int i = 0; i < cells.Length; i++)
            {
                ref InColumn cell = ref cells[i];
                int before = NONE;
                int after = m_firstInColumn[cell.X];
                while (after != NONE && cells[after].Order <= cell.Order)
                {
                    before = after;
                    after = cells[after].Next;
                }
                cell.Next = after;
                if (before == NONE)
                {
                    m_firstInColumn[cell.X] = i;
                }
                else
                {
                    cells[before].Next = i;
                }
            }
        }

        /// <summary>
        /// Each leaf takes a share of the light reaching it, and leaves the rest for those below
        /// </summary>
        private void ShineLight()
        {
            Span<InColumn> leaves = CollectionsMarshal.AsSpan(m_leaves);
            SortIntoColumns(leaves);
            foreach (int first in m_firstInColumn)
            {
                double unshaded = 1;
                for (int i = first; i != NONE && Terrain.IsLit(leaves[i].X, leaves[i].Order); i = leaves[i].Next)
                {
                    leaves[i].Cell.Owner.Gain(m_lightAtRow[leaves[i].Order] * unshaded * Rules.LeafShare, WayOfLife.Plant);
                    unshaded *= 1 - Rules.LeafShare;
                }
            }
        }

        /// <summary>
        /// Each gill takes a share of the warmth reaching it, and leaves the rest for those above
        /// </summary>
        private void WarmGills()
        {
            if (m_gills.Count == 0)
            {
                return;
            }
            Span<InColumn> gills = CollectionsMarshal.AsSpan(m_gills);
            SortIntoColumns(gills);
            foreach (int first in m_firstInColumn)
            {
                double left = 1;
                for (int i = first; i != NONE; i = gills[i].Next)
                {
                    Cell gill = gills[i].Cell;
                    gill.Owner.Gain(Rules.WarmthPerColumn * Terrain.WarmthAt(gill.X, gill.Y) * left * Rules.GillShare, WayOfLife.Ventling);
                    left *= 1 - Rules.GillShare;
                }
            }
        }

        /// <summary>
        /// Nothing harms itself, its parent or its children, or anything much bigger than itself
        /// </summary>
        private static bool CanHarm(Organism organism, Organism victim)
        {
            return victim != organism && !victim.IsCloseFamily(organism) && victim.Cells.Count <= organism.Cells.Count * Rules.LargestVictim;
        }

        /// <summary>
        /// Spikes destroy the cells they touch, all at the same moment, so two spikes destroy each other
        /// </summary>
        private void UseSpikes()
        {
            m_spiked.Clear();
            foreach (Cell spike in m_spikes)
            {
                int square = SquareOf(spike);
                foreach (int offset in m_reach)
                {
                    for (Cell cell = m_cellsAt[square + offset]; cell != null; cell = cell.NextInSquare)
                    {
                        if (cell.Type == CellType.Shell || cell.IsDestroyed || !CanHarm(spike.Owner, cell.Owner))
                        {
                            continue;
                        }
                        cell.IsDestroyed = true;
                        m_spiked.Add((cell, spike));
                    }
                }
            }
            foreach ((Cell cell, Cell spike) in m_spiked)
            {
                double energy = cell.Owner.LoseCell(cell);
                Cell mouth = Rules.MouthsCatchPrey ? ReadyMouthBeside(spike) : null;
                if (mouth == null)
                {
                    LeaveFood(cell, energy, spike.Owner);
                }
                else
                {
                    mouth.Owner.Gain(energy, IsSoft(cell) ? WayOfLife.Grazer : WayOfLife.Hunter);
                    Digest(mouth, energy);
                }
            }
        }

        /// <summary>
        /// A mouth of the same organism that touches the spike and is not still digesting, or null
        /// </summary>
        private Cell ReadyMouthBeside(Cell spike)
        {
            return spike.Owner.Cells.Find(cell => cell.Type == CellType.Mouth && cell.DigestingUntil <= CurrentStep && !cell.IsDestroyed &&
                Math.Abs(cell.X - spike.X) + Math.Abs(cell.Y - spike.Y) == 1);
        }

        private void Digest(Cell mouth, double energy)
        {
            mouth.DigestingUntil = CurrentStep + (long)(energy * Rules.DigestStepsPerEnergy);
        }

        /// <summary>
        /// Each mouth that is not still digesting eats one thing that it touches: a piece of food, a leaf or a gill
        /// </summary>
        private void UseMouths()
        {
            foreach (Cell mouth in m_mouths)
            {
                if (!mouth.IsDestroyed && mouth.DigestingUntil <= CurrentStep)
                {
                    double energy = EatFood(mouth);
                    if (energy == 0)
                    {
                        energy = Bite(mouth);
                    }
                    Digest(mouth, energy);
                }
            }
        }

        /// <summary>
        /// Returns the energy eaten, or 0 if there was nothing to eat
        /// </summary>
        private double EatFood(Cell mouth)
        {
            int square = SquareOf(mouth);
            foreach (int offset in m_reach)
            {
                if ((m_mayHold[square + offset] & FOOD) != 0)
                {
                    Food food = m_foodAt[square + offset];
                    WayOfLife from = food.DestroyedBy != mouth.Owner ? WayOfLife.Scavenger : food.WasSoft ? WayOfLife.Grazer : WayOfLife.Hunter;
                    mouth.Owner.Gain(food.Energy, from);
                    RemoveFood(food);
                    return food.Energy;
                }
            }
            return 0;
        }

        private double Bite(Cell mouth)
        {
            int square = SquareOf(mouth);
            foreach (int offset in m_reach)
            {
                if ((m_mayHold[square + offset] & SOFT) == 0)
                {
                    continue;
                }
                for (Cell cell = m_cellsAt[square + offset]; cell != null; cell = cell.NextInSquare)
                {
                    if (IsSoft(cell) && !cell.IsDestroyed && CanHarm(mouth.Owner, cell.Owner))
                    {
                        double energy = cell.Owner.LoseCell(cell);
                        mouth.Owner.Gain(energy, WayOfLife.Grazer);
                        return energy;
                    }
                }
            }
            return 0;
        }

        /// <summary>
        /// Each organism that can see and move turns towards or away from the nearest thing that matters most to it
        /// </summary>
        private void LookAndReact()
        {
            foreach (Organism organism in m_organisms)
            {
                if (!organism.CanSeeAndMove || !React(organism))
                {
                    organism.StopReacting();
                }
            }
        }

        private bool React(Organism organism)
        {
            Reactions reactions = organism.GeneticCode.Reactions;
            int best = reactions.Count;
            int bestAcross = 0, bestDown = 0;
            foreach ((int across, int down) in m_inSight)
            {
                int x = organism.Eye.X + across;
                int y = organism.Eye.Y + down;
                if (!Terrain.IsOpen(x, y))
                {
                    continue;
                }
                int square = y * m_stride + x;
                if (m_mayHold[square] == 0)
                {
                    continue;
                }
                for (int i = 0; i < best; i++) //only a more important one could change its mind, as the nearest squares come first
                {
                    if (IsSeen(reactions[i].Seen, square, organism))
                    {
                        best = i;
                        bestAcross = across;
                        bestDown = down;
                    }
                }
                if (best == 0)
                {
                    break;
                }
            }
            if (best == reactions.Count)
            {
                return false;
            }
            int direction = reactions[best].IsTowards ? 1 : -1;
            organism.React(bestAcross * direction, bestDown * direction, Terrain);
            return true;
        }

        private bool IsSeen(int seen, int square, Organism by)
        {
            if (seen == Reactions.FOOD)
            {
                return m_foodAt[square] != null;
            }
            for (Cell cell = m_cellsAt[square]; cell != null; cell = cell.NextInSquare)
            {
                if ((int)cell.Type == seen && !cell.IsDestroyed && cell.Owner != by && !cell.Owner.IsCloseFamily(by))
                {
                    return true;
                }
            }
            return false;
        }

        private void LiveDieAndReplicate()
        {
            List<Organism> next = new List<Organism>(m_organisms.Count + 16);
            List<Organism> children = new List<Organism>();
            Organism lastToDie = null;
            foreach (Organism organism in m_organisms)
            {
                organism.Spend(organism.Upkeep);
                if (organism.IsDead)
                {
                    foreach (Cell cell in organism.Cells)
                    {
                        cell.IsDestroyed = true;
                        LeaveFood(cell, organism.EnergyInCell, null);
                    }
                    Tree.Died(organism, CurrentStep);
                    organism.Die();
                    lastToDie = organism;
                    continue;
                }
                next.Add(organism);
                if (!organism.IsWhole)
                {
                    Grow(organism);
                }
                if (organism.CanReplicate)
                {
                    Organism child = Replicate(organism);
                    if (child != null)
                    {
                        children.Add(child);
                    }
                }
            }
            m_organisms = next;
            foreach (Organism child in children)
            {
                AddOrganism(child);
            }
            if (m_organisms.Count == 0 && lastToDie != null)
            {
                LastOrganismToDie = lastToDie;
            }
        }

        private void Grow(Organism organism)
        {
            Cell cell = organism.NextCellToGrow();
            if (cell != null && Terrain.IsOpen(cell.X, cell.Y) && m_cellsAt[SquareOf(cell)] == null)
            {
                organism.Grow(cell);
                PlaceCell(cell);
            }
        }

        /// <summary>
        /// Returns null if there was no room nearby, or the child would cost too much. The parent can then try again next step.
        /// </summary>
        private Organism Replicate(Organism parent)
        {
            GeneticCode code = AllowMutation ? parent.GeneticCode.ForChild() : parent.GeneticCode;
            double left = parent.Energy - code.BirthCost;
            if (left <= 0)
            {
                return null;
            }
            for (int i = 0; i < TRIES_TO_PLACE_CHILD; i++)
            {
                int x = parent.X + Chance.Next(-Rules.SeedDistance, Rules.SeedDistance + 1);
                int y = parent.Y + Chance.Next(-Rules.SeedDistance, Rules.SeedDistance + 1);
                if (HasRoomForChild(code, x, y) &&
                    Terrain.IsClearBetween(parent.X, parent.Y, x, y)) //it cannot drift through rock
                {
                    double given = left * parent.Care / (parent.Care + Rules.KeptAfterBirth);
                    parent.Spend(code.BirthCost + given);
                    Organism child = new Organism(parent, code, x, y, given, CareOfChild(parent));
                    foreach (Cell cell in child.Cells)
                    {
                        PlaceCell(cell);
                    }
                    return child;
                }
            }
            return null;
        }

        private bool HasRoomForChild(GeneticCode code, int x, int y)
        {
            for (int i = 0; i < code.Cells.Count && i < Rules.BirthCells; i++)
            {
                GeneticCode.GrownCell cell = code.Cells[i];
                if (!Terrain.IsOpen(x + cell.X, y + cell.Y) || (m_mayHold[(y + cell.Y) * m_stride + x + cell.X] & CELL) != 0)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Every child cares for its own young a little more or less than its parent did, as with height in people, so that care can evolve gradually
        /// </summary>
        private static double CareOfChild(Organism parent)
        {
            if (!AllowMutation || Rules.CareChange == 0)
            {
                return parent.Care;
            }
            return Math.Clamp(parent.Care * Math.Exp(Rules.CareChange * Chance.Next(-100, 101) / 100), Rules.LEAST_CARE, Rules.MOST_CARE);
        }

        /// <summary>
        /// Drop a piece of food somewhere at random. If some is already there, it is lost.
        /// </summary>
        private void DropFood()
        {
            int x, y;
            do
            {
                x = Chance.Next(1, Width);
                y = Chance.Next(1, Height);
            }
            while (!Terrain.IsOpen(x, y));
            AddFood(new Food(x, y, Rules.FoodEnergy));
        }

        /// <summary>
        /// A dead cell becomes food, in its own square or one beside it
        /// </summary>
        private void LeaveFood(Cell cell, double energy, Organism destroyedBy)
        {
            int square = SquareOf(cell);
            foreach (int offset in m_reach)
            {
                int x = (square + offset) % m_stride;
                int y = (square + offset) / m_stride;
                if (Terrain.IsOpen(x, y) && AddFood(new Food(x, y, energy, destroyedBy, IsSoft(cell))))
                {
                    return;
                }
            }
        }

        private bool AddFood(Food food)
        {
            int square = food.Y * m_stride + food.X;
            if (m_foodAt[square] != null)
            {
                return false;
            }
            m_foodAt[square] = food;
            m_mayHold[square] |= FOOD;
            m_foods.Add(food);
            m_foodByExpiry.Enqueue(food, CurrentStep + Food.FoodExpirySteps);
            FoodCount++;
            return true;
        }

        /// <summary>
        /// Move all food down a row, unless it is on the floor or a ledge, or on top of other food
        /// </summary>
        private void SinkFood()
        {
            m_foods.RemoveAll(food => food.IsGone);
            foreach (Food food in m_foods)
            {
                int square = food.Y * m_stride + food.X;
                if (Terrain.IsOpen(food.X, food.Y + 1) && m_foodAt[square + m_stride] == null)
                {
                    m_foodAt[square] = null;
                    m_mayHold[square] &= unchecked((byte)~FOOD);
                    m_foodAt[square + m_stride] = food;
                    m_mayHold[square + m_stride] |= FOOD;
                    food.Y++;
                }
            }
        }

        private void RemoveFood(Food food)
        {
            if (!food.IsGone)
            {
                food.IsGone = true;
                int square = food.Y * m_stride + food.X;
                m_foodAt[square] = null;
                m_mayHold[square] &= unchecked((byte)~FOOD);
                FoodCount--;
            }
        }

        /// <summary>
        /// Going by steps, not the clock, means that food lasts just as long in fast forward, and does not expire while paused
        /// </summary>
        private void ExpireFood()
        {
            while (m_foodByExpiry.TryPeek(out Food food, out long expiresAtStep) && (food.IsGone || expiresAtStep <= CurrentStep))
            {
                RemoveFood(m_foodByExpiry.Dequeue());
            }
        }

        public IReadOnlyList<Organism> Organisms
        {
            get
            {
                return m_organisms;
            }
        }

        public IEnumerable<Food> Foods
        {
            get
            {
                return m_foods.Where(food => !food.IsGone);
            }
        }

        public int OrganismCount
        {
            get
            {
                return m_organisms.Count;
            }
        }

        public int LargestOrganismSize
        {
            get
            {
                return m_organisms.Count == 0 ? 0 : m_organisms.Max(organism => organism.Cells.Count);
            }
        }

        public static int FoodExpiryTime
        {
            get
            {
                return Food.FoodExpiryTime;
            }
            set
            {
                Food.FoodExpiryTime = value;
            }
        }

        //These include the border of the petri dish when read, but not when set
        public static int WorldHeight
        {
            get
            {
                return s_worldHeight + s_border * 2;
            }
            set
            {
                s_worldHeight = value;
            }
        }

        public static int WorldWidth
        {
            get
            {
                return s_worldWidth + s_border * 2;
            }
            set
            {
                s_worldWidth = value;
            }
        }
    }
}
