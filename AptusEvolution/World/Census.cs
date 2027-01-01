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
    /// A count of who is alive: how they live, and how many different bodies there are
    /// </summary>
    public class Census
    {
        private const int LONGEST_BODY_SHOWN = 24;
        private const int SMALL = 2;    //cells. These are born complete
        private const int LARGE = 5;

        private readonly int[] m_waysOfLife = new int[Enum.GetValues<WayOfLife>().Length];

        public int Species { get; }
        public string CommonestBody { get; } = "";
        public int CommonestPercent { get; }
        public int Seeing { get; }      //those that can react to what they see, as they can move too
        public Reactions CommonestReactions { get; }
        public int LargestAlive { get; }
        public double AverageMoverSize { get; } //cells. The average of everything says little, as single leaves outnumber all else
        public int MostKindsOfCell { get; }     //in any one body
        public int Swimmers { get; }
        public int WithHead { get; }            //of the swimmers
        public int Symmetrical { get; }         //of the swimmers

        /// <summary>
        /// The average energy given to each child, in percent of what its first cells cost, or null if there are none of that size
        /// </summary>
        public double? CareInSmall { get; }
        public double? CareInLarge { get; }

        public Census(IReadOnlyCollection<Organism> organisms)
        {
            Dictionary<string, int> bodies = new Dictionary<string, int>();
            Dictionary<string, (Reactions Reactions, int Count)> reactions = new Dictionary<string, (Reactions, int)>();
            int moverCells = 0;
            foreach (Organism organism in organisms)
            {
                m_waysOfLife[(int)organism.WayOfLife]++;
                LargestAlive = Math.Max(LargestAlive, organism.Cells.Count);
                MostKindsOfCell = Math.Max(MostKindsOfCell, organism.GeneticCode.KindsOfCell);
                if (organism.Speed > 0)
                {
                    Swimmers++;
                    moverCells += organism.Cells.Count;
                    WithHead += organism.GeneticCode.HasHead ? 1 : 0;
                    Symmetrical += organism.GeneticCode.IsSymmetrical ? 1 : 0;
                }
                bodies[organism.GeneticCode.Body] = bodies.GetValueOrDefault(organism.GeneticCode.Body) + 1;
                if (organism.CanSeeAndMove)
                {
                    Seeing++;
                    Reactions own = organism.GeneticCode.Reactions;
                    reactions[own.ToString()] = (own, reactions.GetValueOrDefault(own.ToString()).Count + 1);
                }
            }
            CareInSmall = AverageCare(organisms.Where(organism => organism.GeneticCode.Cells.Count <= SMALL));
            CareInLarge = AverageCare(organisms.Where(organism => organism.GeneticCode.Cells.Count >= LARGE));
            AverageMoverSize = Swimmers == 0 ? 0 : (double)moverCells / Swimmers;
            Species = bodies.Count;
            if (Species > 0)
            {
                KeyValuePair<string, int> commonest = bodies.MaxBy(body => body.Value);
                CommonestBody = commonest.Key;
                CommonestPercent = 100 * commonest.Value / organisms.Count;
            }
            if (Seeing > 0)
            {
                CommonestReactions = reactions.Values.MaxBy(reaction => reaction.Count).Reactions;
            }
        }

        private static double? AverageCare(IEnumerable<Organism> organisms)
        {
            return organisms.Average(organism => (double?)(100 * organism.Care));
        }

        public int CountOf(WayOfLife wayOfLife)
        {
            return m_waysOfLife[(int)wayOfLife];
        }

        /// <summary>
        /// How large and complex bodies are at this moment, and what shape the swimmers are. Sizes count only the cells grown so far.
        /// </summary>
        public string DescribeSizes()
        {
            return $"Largest alive: {LargestAlive} cells\nMost kinds of cell in a body: {MostKindsOfCell}\n" +
                $"Swimmers: {Swimmers} (average {AverageMoverSize:F1} cells)\nWith a head: {WithHead}\nSymmetrical: {Symmetrical}";
        }

        /// <summary>
        /// How much energy parents give their young, beyond what it costs to grow their first cells
        /// </summary>
        public string DescribeCare()
        {
            static string Describe(double? care) => care == null ? "none" : $"{care:F0}%";
            return $"Extra given to each child:\n  by bodies of 1 to {SMALL} cells: {Describe(CareInSmall)}\n  by bodies of {LARGE} or more: {Describe(CareInLarge)}";
        }

        /// <summary>
        /// How many can see, and what most of them do about it
        /// </summary>
        public string DescribeSight()
        {
            return Seeing == 0 ? "Seeing: 0" : $"Seeing: {Seeing}\nMost common reaction: {CommonestReactions} ({CommonestReactions.Describe()})";
        }

        public override string ToString()
        {
            string body = CommonestBody.Length > LONGEST_BODY_SHOWN ? CommonestBody.Substring(0, LONGEST_BODY_SHOWN) + "..." : CommonestBody;
            return $"Species: {Species}\nMost common: {body} ({CommonestPercent}%)";
        }
    }
}
