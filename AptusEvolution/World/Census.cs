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

        private readonly int[] m_waysOfLife = new int[Enum.GetValues<WayOfLife>().Length];

        public int Species { get; }
        public string CommonestBody { get; } = "";
        public int CommonestPercent { get; }

        public Census(IReadOnlyCollection<Organism> organisms)
        {
            Dictionary<string, int> bodies = new Dictionary<string, int>();
            foreach (Organism organism in organisms)
            {
                m_waysOfLife[(int)organism.WayOfLife]++;
                bodies[organism.GeneticCode.Body] = bodies.GetValueOrDefault(organism.GeneticCode.Body) + 1;
            }
            Species = bodies.Count;
            if (Species > 0)
            {
                KeyValuePair<string, int> commonest = bodies.MaxBy(body => body.Value);
                CommonestBody = commonest.Key;
                CommonestPercent = 100 * commonest.Value / organisms.Count;
            }
        }

        public int CountOf(WayOfLife wayOfLife)
        {
            return m_waysOfLife[(int)wayOfLife];
        }

        public override string ToString()
        {
            string body = CommonestBody.Length > LONGEST_BODY_SHOWN ? CommonestBody.Substring(0, LONGEST_BODY_SHOWN) + "..." : CommonestBody;
            return $"Plants: {CountOf(WayOfLife.Plant)}     Scavengers: {CountOf(WayOfLife.Scavenger)}     Grazers: {CountOf(WayOfLife.Grazer)}     " +
                $"Hunters: {CountOf(WayOfLife.Hunter)}     Species: {Species}     Most common: {body} ({CommonestPercent}%)";
        }
    }
}
