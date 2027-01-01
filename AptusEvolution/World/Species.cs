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
    /// A line of organisms with the same body. It begins with one mutation, and ends when the last of them dies.
    /// If another line comes upon the same body by itself, that is another species, as its history is different.
    /// </summary>
    public class Species
    {
        private const double HUE_CHANGE = 0.35;

        public Species Parent { get; }              //null for the first
        public GeneticCode GeneticCode { get; }     //of the first of its kind. The rest have the same body, but can differ in behaviour
        public long FirstStep { get; }
        public long LastStep { get; private set; }  //only when none are left
        public int Alive { get; private set; }
        public int MostAlive { get; private set; }

        /// <summary>
        /// Only for drawing. The colour of its skin, from 0 to 1 and round again, which is close to that of the species it came from.
        /// </summary>
        public double Hue { get; }

        private readonly int[] m_waysOfLife = new int[Enum.GetValues<WayOfLife>().Length];  //how each one that died had lived
        private List<(long Step, int Alive)> m_history = new List<(long, int)>();

        public Species(Species parent, GeneticCode geneticCode, long step)
        {
            Parent = parent;
            GeneticCode = geneticCode;
            FirstStep = step;
            Hue = parent == null ? 0 : parent.Hue + (ShadeOf(geneticCode.Body) - 0.5) * HUE_CHANGE;
        }

        /// <summary>
        /// A number from 0 to 1 that is always the same for the same body. It must not use Chance, as that would change history.
        /// </summary>
        private static double ShadeOf(string body)
        {
            uint mixed = 2166136261;
            foreach (char letter in body)
            {
                mixed = unchecked((mixed ^ letter) * 16777619);
            }
            return (mixed >> 8 & 0xFFFF) / 65535.0;
        }

        public IReadOnlyList<int> WaysOfLife
        {
            get
            {
                return m_waysOfLife;
            }
        }

        /// <summary>
        /// How many were alive, every so often
        /// </summary>
        public IReadOnlyList<(long Step, int Alive)> History
        {
            get
            {
                return m_history;
            }
        }

        public bool HasSameBody(GeneticCode code)
        {
            //The body can be written differently and still be the same, as when a piece of it has just been named as a part
            return code.Body == GeneticCode.Body || (code.Cells.Count == GeneticCode.Cells.Count &&
                code.Cells.Zip(GeneticCode.Cells).All(pair => pair.First.Type == pair.Second.Type && pair.First.X == pair.Second.X && pair.First.Y == pair.Second.Y));
        }

        public void Born()
        {
            Alive++;
            MostAlive = Math.Max(MostAlive, Alive);
        }

        public void Died(WayOfLife wayOfLife, long step)
        {
            m_waysOfLife[(int)wayOfLife]++;
            Alive--;
            LastStep = step;
        }

        public void Record(long step)
        {
            m_history.Add((step, Alive));
        }

        /// <summary>
        /// Keep only the records from every so many steps
        /// </summary>
        public void ThinHistory(long every)
        {
            m_history.RemoveAll(record => record.Step % every != 0);
        }

        public void ForgetHistory()
        {
            m_history = new List<(long, int)>();
        }
    }
}
