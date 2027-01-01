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

using Evolution.World;
using System;
using System.Collections.Generic;
using System.Text;

namespace Evolution.Replicator
{
    /// <summary>
    /// What an organism does about the things it sees, such as  S-F+
    ///
    /// Each reaction is a letter for what is seen (a type of cell, or F for food), then + to go towards it, or - to get away.
    /// They are in order of importance: the first that is in sight is the one that counts. So S-F+ means: get away from spikes,
    /// but if there are none, go to food.
    ///
    /// Reactions never change: mutating gives new ones.
    /// </summary>
    public class Reactions
    {
        private const string SEEN = "LMTSHEFG";     //in the order of CellType, except that food takes the place of plain cells, which no longer evolve
        public const int FOOD = 6;
        private static readonly string[] s_names = { "leaves", "mouths", "tails", "spikes", "shells", "eyes", "food", "gills" };    //in the order of SEEN
        private const char TOWARDS = '+';
        private const char AWAY = '-';
        private const int MAX_REACTIONS = 4;

        public readonly struct Reaction
        {
            public readonly int Seen;       //a CellType, or FOOD
            public readonly bool IsTowards;

            public Reaction(int seen, bool isTowards)
            {
                Seen = seen;
                IsTowards = isTowards;
            }
        }

        private readonly List<Reaction> m_reactions = new List<Reaction>();
        private readonly string m_text;

        public Reactions(string text)
        {
            for (int i = 0; i + 1 < text.Length && m_reactions.Count < MAX_REACTIONS; i += 2)
            {
                int seen = SEEN.IndexOf(text[i]);
                if (seen >= 0)
                {
                    m_reactions.Add(new Reaction(seen, text[i + 1] == TOWARDS));
                }
            }
            m_text = Write();
        }

        private Reactions(List<Reaction> reactions)
        {
            m_reactions = reactions;
            m_text = Write();
        }

        public int Count
        {
            get
            {
                return m_reactions.Count;
            }
        }

        public Reaction this[int index]
        {
            get
            {
                return m_reactions[index];
            }
        }

        private string Write()
        {
            StringBuilder text = new StringBuilder();
            foreach (Reaction reaction in m_reactions)
            {
                text.Append(SEEN[reaction.Seen]).Append(reaction.IsTowards ? TOWARDS : AWAY);
            }
            return text.ToString();
        }

        public override string ToString()
        {
            return m_text;
        }

        /// <summary>
        /// The reactions in words, such as  avoid spikes, then seek food
        /// </summary>
        public string Describe()
        {
            List<string> words = new List<string>();
            foreach (Reaction reaction in m_reactions)
            {
                words.Add((reaction.IsTowards ? "seek " : "avoid ") + s_names[reaction.Seen]);
            }
            return String.Join(", then ", words);
        }

        private static Reaction RandomReaction()
        {
            return new Reaction(Chance.Next(0, GeneticCode.CanGrowGills ? SEEN.Length : SEEN.Length - 1), Chance.Next(0, 2) == 0);
        }

        /// <summary>
        /// Add, remove, replace or reverse one reaction. There is always at least one left.
        /// </summary>
        public Reactions Mutate()
        {
            List<Reaction> reactions = new List<Reaction>(m_reactions);
            if (reactions.Count == 0)
            {
                reactions.Add(RandomReaction());
                return new Reactions(reactions);
            }
            int index = Chance.Next(0, reactions.Count);
            switch (Chance.Next(0, 4))
            {
                case 0 when reactions.Count < MAX_REACTIONS:
                    {
                        reactions.Insert(Chance.Next(0, reactions.Count + 1), RandomReaction());
                        break;
                    }
                case 1 when reactions.Count > 1:
                    {
                        reactions.RemoveAt(index);
                        break;
                    }
                case 2:
                    {
                        reactions[index] = RandomReaction();
                        break;
                    }
                default:
                    {
                        reactions[index] = new Reaction(reactions[index].Seen, !reactions[index].IsTowards);
                        break;
                    }
            }
            return new Reactions(reactions);
        }
    }
}
