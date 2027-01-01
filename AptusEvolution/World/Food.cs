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
using System.Configuration;

namespace Evolution.World
{
    /// <summary>
    /// A piece of food, which either fell into the world or was once a cell
    /// </summary>
    public class Food
    {
        //Steps the simulation takes each second at normal speed, used to turn the expiry time from seconds into steps
        public const int STEPS_PER_SECOND = 60;

        private static volatile int s_foodExpiryTime = Convert.ToInt32(ConfigurationManager.AppSettings["FoodExpiryTimeSeconds"]);

        public readonly int X;
        public int Y;       //changes, as food sinks
        public readonly double Energy;

        //If this was a cell destroyed by a spike, whose spike it was, and whether the cell was a leaf or a gill
        public readonly Organism DestroyedBy;
        public readonly bool WasSoft;

        public bool IsGone;

        public Food(int x, int y, double energy, Organism destroyedBy = null, bool wasSoft = false)
        {
            X = x;
            Y = y;
            Energy = energy;
            DestroyedBy = destroyedBy;
            WasSoft = wasSoft;
        }

        /// <summary>
        /// How long food lasts, in seconds at normal speed
        /// </summary>
        public static int FoodExpiryTime
        {
            get
            {
                return s_foodExpiryTime;
            }
            set
            {
                s_foodExpiryTime = value;
            }
        }

        /// <summary>
        /// How long food lasts, in steps, so that it is the same at any speed
        /// </summary>
        public static int FoodExpirySteps
        {
            get
            {
                return s_foodExpiryTime * STEPS_PER_SECOND;
            }
        }
    }
}
