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

namespace Evolution.Replicator
{
    /// <summary>
    /// What a cell does. Each has a letter in the genetic code (see GeneticCode), and its costs are in Rules.
    /// </summary>
    public enum CellType
    {
        Leaf,   //makes energy from light
        Mouth,  //eats food, and bites leaves
        Tail,   //moves the organism
        Spike,  //destroys cells it touches
        Shell,  //cannot be harmed
        Eye,    //sees what is nearby, so that the organism can react
        Plain,  //does nothing. Only found in histories saved before cells had types
        Gill    //makes energy from warm water, as a leaf does from light
    }
}
