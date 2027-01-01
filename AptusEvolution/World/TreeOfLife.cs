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

namespace Evolution.World
{
    /// <summary>
    /// Every species that came to something, and who it descended from. It only watches, and has no effect on the world.
    ///
    /// Most mutations soon die out, so a species that never had many alive is not kept here. If it has descendants they still lead back
    /// to it, and if not, nothing does and it is forgotten. That way a long run does not fill up the memory.
    /// </summary>
    public class TreeOfLife
    {
        public const int FEWEST_WORTH_KEEPING = 5;
        private const int MOST_RECORDS = 1000;  //for each species

        /// <summary>
        /// A species as it was when the tree was looked at, and where it goes in the picture
        /// </summary>
        public class Branch
        {
            public Species Species { get; init; }
            public int Alive { get; init; }
            public int MostAlive { get; init; }
            public long LastStep { get; init; }
            public WayOfLife WayOfLife { get; init; }
            public (long Step, int Alive)[] History { get; init; }
            public Branch From { get; internal set; }       //the nearest ancestor that is shown, or null for the first
            public long BranchStep { get; internal set; }   //when its line left that ancestor. There may have been rarer species in between
            public int Row { get; internal set; }
            internal List<Branch> Branches { get; } = new List<Branch>();
        }

        private readonly List<Species> m_kept = new List<Species>();
        private readonly HashSet<Species> m_living = new HashSet<Species>();
        private readonly List<Species> m_first = new List<Species>();
        private long m_recordEvery = 100;

        public int KeptCount
        {
            get
            {
                return m_kept.Count;
            }
        }

        public void Born(Organism organism, long step)
        {
            Species parent = organism.Parent?.Species;
            Species species = parent ?? m_first.Find(first => first.HasSameBody(organism.GeneticCode));
            if (species == null || !species.HasSameBody(organism.GeneticCode))
            {
                species = new Species(parent, organism.GeneticCode, step);
                if (parent == null)
                {
                    m_first.Add(species);
                }
            }
            organism.Species = species;
            m_living.Add(species);
            bool wasWorthKeeping = species.MostAlive >= FEWEST_WORTH_KEEPING;
            species.Born();
            if (!wasWorthKeeping && species.MostAlive >= FEWEST_WORTH_KEEPING)
            {
                m_kept.Add(species);
            }
        }

        public void Died(Organism organism, long step)
        {
            Species species = organism.Species;
            species.Died(organism.WayOfLife, step);
            if (species.Alive == 0)
            {
                m_living.Remove(species);
                if (species.MostAlive < FEWEST_WORTH_KEEPING)
                {
                    species.ForgetHistory();
                }
            }
        }

        /// <summary>
        /// Record how many of each species there are, every so often. As the run gets longer that becomes less often, so that there is never too much.
        /// </summary>
        public void Record(long step)
        {
            if (step % m_recordEvery != 0)
            {
                return;
            }
            if (step / m_recordEvery > MOST_RECORDS)
            {
                m_recordEvery *= 2;
                foreach (Species species in m_kept.Union(m_living))
                {
                    species.ThinHistory(m_recordEvery);
                }
                if (step % m_recordEvery != 0)
                {
                    return;
                }
            }
            foreach (Species species in m_living)
            {
                species.Record(step);
            }
        }

        /// <summary>
        /// The tree, from the top row down. Only species that once had at least this many alive are in it, and the first, where it all began.
        /// </summary>
        /// <param name="isLivingOnly">leave out every branch that has died out</param>
        public List<Branch> Look(int atLeast, bool isLivingOnly, IEnumerable<Organism> organisms)
        {
            Dictionary<Species, int[]> waysOfLifeNow = new Dictionary<Species, int[]>();
            foreach (Organism organism in organisms)
            {
                if (!waysOfLifeNow.TryGetValue(organism.Species, out int[] ways))
                {
                    waysOfLifeNow[organism.Species] = ways = organism.Species.WaysOfLife.ToArray();
                }
                ways[(int)organism.WayOfLife]++;
            }

            IEnumerable<Species> shown = m_first.Union(m_kept.Where(species => species.MostAlive >= atLeast));
            if (isLivingOnly)
            {
                HashSet<Species> hasLiving = new HashSet<Species>();
                foreach (Species species in shown.Where(species => species.Alive > 0))
                {
                    for (Species ancestor = species; ancestor != null && hasLiving.Add(ancestor); ancestor = ancestor.Parent) {}
                }
                shown = shown.Where(species => species.Parent == null || hasLiving.Contains(species));
            }
            Dictionary<Species, Branch> branches = shown.ToDictionary(species => species, species =>
            {
                IReadOnlyList<int> ways = waysOfLifeNow.GetValueOrDefault(species) ?? species.WaysOfLife;
                return new Branch
                {
                    Species = species,
                    Alive = species.Alive,
                    MostAlive = species.MostAlive,
                    LastStep = species.LastStep,
                    WayOfLife = Enum.GetValues<WayOfLife>().MaxBy(way => ways[(int)way]),
                    History = species.History.ToArray()
                };
            });

            List<Branch> first = new List<Branch>();
            foreach (Branch branch in branches.Values)
            {
                Species start = branch.Species;
                while (start.Parent != null && !branches.ContainsKey(start.Parent))
                {
                    start = start.Parent;
                }
                branch.BranchStep = start.FirstStep;
                branch.From = start.Parent == null ? null : branches[start.Parent];
                (branch.From?.Branches ?? first).Add(branch);
            }

            //Each goes below the one it came from, with the latest to leave nearest to it. Then no line has to cross another
            List<Branch> rows = new List<Branch>(branches.Count);
            Stack<Branch> waiting = new Stack<Branch>(first.OrderByDescending(branch => branch.BranchStep));
            while (waiting.Count > 0)
            {
                Branch branch = waiting.Pop();
                branch.Row = rows.Count;
                rows.Add(branch);
                foreach (Branch child in branch.Branches.OrderBy(child => child.BranchStep))
                {
                    waiting.Push(child);
                }
            }
            return rows;
        }
    }
}
