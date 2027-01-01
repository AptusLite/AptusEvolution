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

using System;

namespace Evolution.World
{
    /// <summary>
    /// The only source of chance in the simulation. Starting it with the same seed gives the same history again.
    /// </summary>
    public static class Chance
    {
        private static readonly object s_lock = new object();
        private static Random s_rand = new Random();

        public static void Restart(int seed)
        {
            lock (s_lock)
            {
                s_rand = new Random(seed);
            }
        }

        /// <summary>
        /// A whole number from min up to, but not including, max
        /// </summary>
        public static int Next(int min, int max)
        {
            lock (s_lock)
            {
                return s_rand.Next(min, max);
            }
        }
    }
}
