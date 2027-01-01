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
using System.Diagnostics;
using System.Linq;

namespace Evolution.World
{
    /// <summary>
    /// A long leap forward in time, without drawing anything on the way. It notes how the world changes, and has no effect on it.
    /// The world's own thread fills this in, while the window reads it.
    /// </summary>
    public class Jump
    {
        public const int COMMON = 10;           //how many of a species there must be to call it common
        private const int MOST_MOMENTS = 240;   //to remember, which is plenty for a small chart

        /// <summary>
        /// How many lived in each way, in the order of WayOfLife
        /// </summary>
        public record Moment(long Step, int[] Alive);

        /// <summary>
        /// What is compared from before and after
        /// </summary>
        public class Look
        {
            public long Step { get; }
            public HashSet<Species> Common { get; }
            public double KindsOfCell { get; }          //in an average body
            public Species MostComplex { get; }         //of the common ones, or of all if there are none. Null if there is no life

            public Look(Environment environment)
            {
                Step = environment.CurrentStep;
                HashSet<Species> living = environment.Organisms.Select(organism => organism.Species).ToHashSet();
                Common = living.Where(species => species.Alive >= COMMON).ToHashSet();
                KindsOfCell = environment.OrganismCount == 0 ? 0 : environment.Organisms.Average(organism => organism.GeneticCode.KindsOfCell);
                MostComplex = (Common.Count > 0 ? Common : living).OrderByDescending(species => species.GeneticCode.KindsOfCell)
                    .ThenByDescending(species => species.GeneticCode.CellCount).ThenBy(species => species.FirstStep).FirstOrDefault();
            }
        }

        public long Steps { get; }      //how far it was asked to go
        public Look Before { get; }
        public Look After { get; private set; }     //null until it is over

        private readonly long m_momentEvery;
        private readonly List<Moment> m_moments = new List<Moment>();
        private readonly Stopwatch m_watch = Stopwatch.StartNew();
        private long m_stepsDone;

        public Jump(Environment environment, long steps)
        {
            Steps = steps;
            m_momentEvery = Math.Max(1, steps / MOST_MOMENTS);
            Before = new Look(environment);
            Note(environment);
        }

        public long StepsDone
        {
            get
            {
                return System.Threading.Interlocked.Read(ref m_stepsDone);
            }
        }

        public bool IsOver
        {
            get
            {
                return After != null;
            }
        }

        /// <summary>
        /// Going by the speed so far, or null if it is too early to tell
        /// </summary>
        public TimeSpan? TimeLeft
        {
            get
            {
                const double SECONDS_TO_JUDGE = 2;
                long done = StepsDone;
                return done == 0 || m_watch.Elapsed.TotalSeconds < SECONDS_TO_JUDGE ? null : m_watch.Elapsed * ((double)(Steps - done) / done);
            }
        }

        /// <summary>
        /// A copy, as more may be added at any time
        /// </summary>
        public Moment[] Moments
        {
            get
            {
                lock (m_moments)
                {
                    return m_moments.ToArray();
                }
            }
        }

        /// <summary>
        /// Call this after each step. Returns whether it has gone as far as it was asked to.
        /// </summary>
        public bool HasArrived(Environment environment)
        {
            long done = environment.CurrentStep - Before.Step;
            System.Threading.Interlocked.Exchange(ref m_stepsDone, done);
            if (done > 0 && done % m_momentEvery == 0)
            {
                Note(environment);
            }
            return done >= Steps;
        }

        public void Finish(Environment environment)
        {
            if (m_moments[^1].Step != environment.CurrentStep)
            {
                Note(environment);
            }
            After = new Look(environment);
        }

        private void Note(Environment environment)
        {
            int[] alive = new int[Enum.GetValues<WayOfLife>().Length];
            foreach (Organism organism in environment.Organisms)
            {
                alive[(int)organism.WayOfLife]++;
            }
            lock (m_moments)
            {
                m_moments.Add(new Moment(environment.CurrentStep, alive));
            }
        }
    }
}
