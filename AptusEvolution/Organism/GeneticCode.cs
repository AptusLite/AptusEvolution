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
using System.Linq;
using System.Text;

namespace Evolution.Replicator
{
    /// <summary>
    /// The instructions for growing and moving an organism, such as  S>M>T&lt;^E|RANDOM|120|20|S-F+
    ///
    /// The first part grows the body. Each letter is a cell, and each arrow says which way to go before growing the next one:
    ///     L leaf, M mouth, T tail, S spike, H shell, E eye     &lt; left, > right, ^ up, v down
    /// Several arrows in a row go back over cells already grown, so that a body can branch. A cell that would land on another,
    /// or not touch the body, is not grown, but stays in the code and may matter again after another mutation.
    ///
    /// Then come the movement, the steps taken before a wanderer turns, and the chance of a mutation at each birth, in percent,
    /// and last, the reactions to what it sees (see Reactions).
    ///
    /// A code never changes: mutating gives a new one. This lets a whole family share one, and the body that it grows.
    /// </summary>
    public class GeneticCode
    {
        private const string LETTERS = "LMTSHEc";   //in the order of CellType
        private const int TYPES_IN_USE = 6;         //all but plain cells, which no longer evolve
        private const string ARROWS = "<>^v";
        private const char DELIMITER = '|';
        private const int PARTS = 5;

        public const int MIN_MUTATION_PERCENT = 1;
        public const int MAX_MUTATION_PERCENT = 30;
        public const int MAX_TURN_STEPS = 500;

        public readonly struct GrownCell
        {
            public readonly CellType Type;
            public readonly int X;
            public readonly int Y;

            public GrownCell(CellType type, int x, int y)
            {
                Type = type;
                X = x;
                Y = y;
            }
        }

        //One cell of the code, and the arrows to follow before growing it
        private readonly struct Gene
        {
            public readonly string Arrows;
            public readonly char Letter;

            public Gene(string arrows, char letter)
            {
                Arrows = arrows;
                Letter = letter;
            }
        }

        public string Body { get; }
        public Movement Movement { get; }
        public int TurnSteps { get; }
        public int MutationPercent { get; }
        public Reactions Reactions { get; }

        /// <summary>
        /// The cells that the code grows, placed around the first one, which is at 0,0
        /// </summary>
        public IReadOnlyList<GrownCell> Cells { get; }

        /// <summary>
        /// The energy it takes to grow the whole body
        /// </summary>
        public double GrowCost { get; }

        public GeneticCode(string body, Movement movement, int turnSteps, int mutationPercent, Reactions reactions)
        {
            Body = body;
            Movement = movement;
            TurnSteps = turnSteps;
            MutationPercent = mutationPercent;
            Reactions = reactions;
            Cells = Grow(ReadGenes(body));
            GrowCost = Cells.Sum(cell => Rules.GrowCost[(int)cell.Type]);
        }

        /// <summary>
        /// Read a code back from its text, for the Organism Viewer. Histories saved before organisms could see hold only the body.
        /// </summary>
        public static GeneticCode Parse(string text)
        {
            string[] parts = text.Split(DELIMITER);
            if (parts.Length == PARTS && Enum.TryParse(parts[1], out Movement movement) && int.TryParse(parts[2], out int turnSteps) && int.TryParse(parts[3], out int mutationPercent))
            {
                return new GeneticCode(parts[0], movement, turnSteps, mutationPercent, new Reactions(parts[4]));
            }
            return new GeneticCode(parts[0], Movement.NONE, 1, MIN_MUTATION_PERCENT, new Reactions(String.Empty));
        }

        public override string ToString()
        {
            return Body + DELIMITER + Movement + DELIMITER + TurnSteps + DELIMITER + MutationPercent + DELIMITER + Reactions;
        }

        private static List<Gene> ReadGenes(string body)
        {
            List<Gene> genes = new List<Gene>();
            StringBuilder arrows = new StringBuilder();
            foreach (char character in body)
            {
                if (ARROWS.Contains(character))
                {
                    arrows.Append(character);
                }
                else if (LETTERS.Contains(character))
                {
                    genes.Add(new Gene(arrows.ToString(), character));
                    arrows.Clear();
                }
            }
            return genes;
        }

        private static string WriteGenes(List<Gene> genes)
        {
            StringBuilder body = new StringBuilder();
            foreach (Gene gene in genes)
            {
                body.Append(gene.Arrows).Append(gene.Letter);
            }
            return body.ToString();
        }

        private static List<GrownCell> Grow(List<Gene> genes)
        {
            List<GrownCell> cells = new List<GrownCell>();
            HashSet<(int, int)> taken = new HashSet<(int, int)>();
            int x = 0, y = 0;
            foreach (Gene gene in genes)
            {
                foreach (char arrow in gene.Arrows)
                {
                    x += arrow == '>' ? 1 : arrow == '<' ? -1 : 0;
                    y += arrow == 'v' ? 1 : arrow == '^' ? -1 : 0;
                }
                bool touchesBody = cells.Count == 0 || taken.Contains((x - 1, y)) || taken.Contains((x + 1, y)) || taken.Contains((x, y - 1)) || taken.Contains((x, y + 1));
                if (touchesBody && !taken.Contains((x, y)))
                {
                    if (cells.Count == 0)
                    {
                        x = y = 0;
                    }
                    taken.Add((x, y));
                    cells.Add(new GrownCell((CellType)LETTERS.IndexOf(gene.Letter), x, y));
                }
            }
            return cells;
        }

        /// <summary>
        /// The code for a child: usually this same code, but sometimes with a single mutation
        /// </summary>
        public GeneticCode ForChild()
        {
            return Chance.Next(0, 100) < MutationPercent ? Mutate() : this;
        }

        /// <summary>
        /// Make one change. Nearly all are small, so that the child of a good design is usually a good design too.
        /// </summary>
        public GeneticCode Mutate()
        {
            List<Gene> genes = ReadGenes(Body);
            int roll = Chance.Next(0, 100);
            if (roll < 30)
            {
                SwapCell(genes);
            }
            else if (roll < 50)
            {
                return MutateBehaviour();
            }
            else if (roll < 65)
            {
                ChangeArrow(genes);
            }
            else if (roll < 80)
            {
                AddCell(genes);
            }
            else if (roll < 95)
            {
                RemoveCell(genes);
            }
            else if (roll < 99)
            {
                DuplicateSection(genes);
            }
            else
            {
                Mirror(genes);
            }
            return new GeneticCode(WriteGenes(genes), Movement, TurnSteps, MutationPercent, Reactions);
        }

        private GeneticCode MutateBehaviour()
        {
            if (Chance.Next(0, 2) == 0)
            {
                return new GeneticCode(Body, Movement, TurnSteps, MutationPercent, Reactions.Mutate());
            }
            switch (Chance.Next(0, 3))
            {
                case 0:
                    {
                        int count = Enum.GetValues(typeof(Movement)).Length;
                        Movement other = (Movement)(((int)Movement + Chance.Next(1, count)) % count);
                        return new GeneticCode(Body, other, TurnSteps, MutationPercent, Reactions);
                    }
                case 1:
                    {
                        int change = Math.Max(1, TurnSteps / 3);
                        int turnSteps = Math.Clamp(TurnSteps + Chance.Next(-change, change + 1), 1, MAX_TURN_STEPS);
                        return new GeneticCode(Body, Movement, turnSteps, MutationPercent, Reactions);
                    }
                default:
                    {
                        int percent = Math.Clamp(MutationPercent + Chance.Next(-3, 4), MIN_MUTATION_PERCENT, MAX_MUTATION_PERCENT);
                        return new GeneticCode(Body, Movement, TurnSteps, percent, Reactions);
                    }
            }
        }

        private static char RandomArrow()
        {
            return ARROWS[Chance.Next(0, ARROWS.Length)];
        }

        private static char RandomLetter()
        {
            return LETTERS[Chance.Next(0, TYPES_IN_USE)];
        }

        private static void SwapCell(List<Gene> genes)
        {
            int index = Chance.Next(0, genes.Count);
            char letter = genes[index].Letter;
            while (letter == genes[index].Letter)
            {
                letter = RandomLetter();
            }
            genes[index] = new Gene(genes[index].Arrows, letter);
        }

        /// <summary>
        /// Turn, add or take away one arrow
        /// </summary>
        private static void ChangeArrow(List<Gene> genes)
        {
            if (genes.Count == 1)
            {
                AddCell(genes); //there are no arrows yet
                return;
            }
            int index = Chance.Next(1, genes.Count);
            string arrows = genes[index].Arrows;
            int position = Chance.Next(0, arrows.Length);
            switch (Chance.Next(0, 3))
            {
                case 0:
                    {
                        arrows = arrows.Insert(position, RandomArrow().ToString());
                        break;
                    }
                case 1 when arrows.Length > 1:
                    {
                        arrows = arrows.Remove(position, 1);
                        break;
                    }
                default:
                    {
                        arrows = arrows.Remove(position, 1).Insert(position, RandomArrow().ToString());
                        break;
                    }
            }
            genes[index] = new Gene(arrows, genes[index].Letter);
        }

        private static void AddCell(List<Gene> genes)
        {
            if (genes.Count >= Rules.MAX_CELLS)
            {
                return;
            }
            int index = Chance.Next(0, genes.Count + 1);
            if (index == 0) //a new first cell, so the old one needs an arrow
            {
                genes[0] = new Gene(RandomArrow().ToString(), genes[0].Letter);
                genes.Insert(0, new Gene(String.Empty, RandomLetter()));
            }
            else
            {
                genes.Insert(index, new Gene(RandomArrow().ToString(), RandomLetter()));
            }
        }

        private static void RemoveCell(List<Gene> genes)
        {
            if (genes.Count == 1)
            {
                SwapCell(genes); //something has to be left
                return;
            }
            int index = Chance.Next(0, genes.Count);
            genes.RemoveAt(index);
            if (index == 0)
            {
                genes[0] = new Gene(String.Empty, genes[0].Letter);
            }
        }

        /// <summary>
        /// Copy part of the code and put it straight after the original. The spare copy is then free to become something new.
        /// </summary>
        private static void DuplicateSection(List<Gene> genes)
        {
            int start = Chance.Next(0, genes.Count);
            int length = Chance.Next(1, genes.Count - start + 1);
            if (genes.Count + length > Rules.MAX_CELLS)
            {
                return;
            }
            List<Gene> copy = genes.GetRange(start, length);
            if (copy[0].Arrows.Length == 0)
            {
                copy[0] = new Gene(RandomArrow().ToString(), copy[0].Letter);
            }
            genes.InsertRange(start + length, copy);
        }

        private static void Mirror(List<Gene> genes)
        {
            bool leftAndRight = Chance.Next(0, 2) == 0;
            for (int i = 0; i < genes.Count; i++)
            {
                string arrows = new string(genes[i].Arrows.Select(arrow => MirrorArrow(arrow, leftAndRight)).ToArray());
                genes[i] = new Gene(arrows, genes[i].Letter);
            }
        }

        private static char MirrorArrow(char arrow, bool leftAndRight)
        {
            switch (arrow)
            {
                case '<': return leftAndRight ? '>' : arrow;
                case '>': return leftAndRight ? '<' : arrow;
                case '^': return leftAndRight ? arrow : 'v';
                default: return leftAndRight ? arrow : '^';
            }
        }
    }
}
