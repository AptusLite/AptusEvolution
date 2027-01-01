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
    /// The rules that every organism lives by. Nothing here says what a plant or a hunter is: only what each cell costs and can do.
    /// </summary>
    public static class Rules
    {
        //Light falls from the top of the world, and only light, vents and falling food bring energy into it
        public static double LightPerColumn = 0.05;      //energy entering each column of the world, each step
        public static double LightHalvesEvery = 50;      //rows
        public static double LeafShare = 0.5;            //how much of the light reaching it a leaf takes

        //Warm water rises from vents in the sea floor. It is light turned upside down, and the only energy there is in the dark
        public static double WarmthPerColumn = 0.2;      //energy entering each column over the middle of a vent, each step
        public static double WarmthHalvesEvery = 20;     //rows
        public static double GillShare = 0.5;            //how much of the warmth reaching it a gill takes
        public static int VentReach = 24;                //squares to each side of its middle
        public static int ColumnsForEachVent = 200;

        public static double FoodEnergy = Convert.ToDouble(ConfigurationManager.AppSettings["FoodValueWhenConsumed"], System.Globalization.CultureInfo.InvariantCulture);
        public static double DeadCellEnergy = 5.9;       //must be less than any cell costs to grow, so that death never makes energy
        public static double DigestStepsPerEnergy = 10;  //how long a mouth rests after a meal, for each unit of energy in it
        public static double SizeSaving = 0.6;           //larger bodies need less energy for each cell, as in nature (Kleiber's law)
        public static bool BodiesHoldEnergy = true;      //a dead cell leaves its share of the energy its owner had stored
        public static int BirthCells = 2;                //a child is born with the first cells of its code, and grows the rest itself
        public static double LargestVictim = 2;          //nothing can harm an organism with more than this many times its own cells
        public static bool MouthsCatchPrey = true;       //a mouth touching a spike swallows what the spike destroys, before it can drift away
        public static int StepsBetweenFoodDrops = 100;
        public static int FoodSinksEvery = 6;            //steps for each row, so that the dark depths are fed by the life above. 0 for never

        public static int LifeSpan = 2500;               //steps, for a single cell
        public static double LongerLives = 0.5;          //larger bodies live longer, as in nature: here, by the square root of their size
        public static double FirstCare = 0.5;            //energy given to each child, as a share of what its first cells cost
        public static double CareChange = 0.3;           //the most that a child's own care can differ from its parent's, either way. 0 to keep them all the same
        public static double KeptAfterBirth = 0.5;       //what a parent keeps for itself, as the same kind of share
        public const double LEAST_CARE = 0.02;
        public const double MOST_CARE = 20;

        public static int SeedDistance = 12;             //how far from its parent a child can start, in squares
        public static double WaterResistance = 1;        //for each square of a body's width, as it is the front that pushes the water aside
        public static double WeightResistance = 0.5;     //for each unit of weight
        public static double OffCentreWaste = 2;         //how much of a push is lost if it is off centre
        public static double OffCentreTurning = 0.2;     //quarter turns for each square swum, and each square that the push is off centre
        public const double MAX_SPEED = 2;               //squares a step. Cells reach one square, so at this speed nothing is skipped
        public const int MAX_CELLS = 64;

        public static int PartPercent = 8;               //mutations that name a piece of the body, so that it can be used again
        public static int OneCopyPercent = 85;          //changes to a part used more than once that change only one copy, which becomes a part of its own
        public static bool PartsCanMirror = true;        //lets mutations grow a part on both sides of the body
        public static int Sight = 12;                    //how far an eye sees, in squares across plus squares down. 0 makes every eye blind
        public static int LookEvery = 10;                //steps

        //For each type of cell, in the order of CellType:    Leaf   Mouth  Tail   Spike  Shell   Eye    Plain  Gill
        public static readonly double[] GrowCost =          { 6,     8,     8,     8,     8,      6,     6,     6 };
        public static readonly double[] Upkeep =            { 0.006, 0.004, 0.008, 0.004, 0.0025, 0.008, 0.001, 0.006 };
        public static readonly double[] Weight =            { 1,     1,     1,     1,     3,      0.5,   1,     1 };

        /// <summary>
        /// The light at a row, before any shade
        /// </summary>
        public static double LightAt(int y)
        {
            return LightPerColumn * Math.Pow(2, -y / LightHalvesEvery);
        }
    }
}
