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
    /// A body can use parts, which come after it:  M>1>1>E,TvS  has a part, TvS, and grows it twice. What follows a part is placed from where
    /// the part began, so parts hang from the body like legs. Changing a part can change every copy of it, but more often one copy
    /// becomes a part of its own and only that one changes, just as real genes are copied and then drift apart.
    /// 4, 5 and 6 are also parts 1, 2 and 3, but grown on both sides of the body, each the mirror image of the other.
    ///
    /// Then come the movement, the steps taken before a wanderer turns, and the chance of a mutation at each birth, in percent,
    /// and last, the reactions to what it sees (see Reactions).
    ///
    /// A code never changes: mutating gives a new one. This lets a whole family share one, and the body that it grows.
    /// </summary>
    public class GeneticCode
    {
        private const string LETTERS = "LMTSHEcG";   //in the order of CellType
        private const string EVOLVING = "LMTSHEG";  //all but plain cells, which no longer evolve. Gills are last, as without vents there are none
        private const string ARROWS = "<>^v";
        private const char DELIMITER = '|';
        private const int PIECES = 5;               //body, movement, turn steps, mutation and reactions
        private const char PART_DELIMITER = ',';
        private const int MAX_PARTS = 3;
        private const int LONGEST_NEW_PART = 5;     //cells

        /// <summary>
        /// Whether mutations can make gills. Set for each world, as they would only be a burden in one without vents.
        /// </summary>
        public static bool CanGrowGills { get; set; }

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

        //One cell of the code, or a part named by its number, and the arrows to follow before growing it
        private readonly struct Gene
        {
            public readonly string Arrows;
            public readonly char Letter;

            public Gene(string arrows, char letter)
            {
                Arrows = arrows;
                Letter = letter;
            }

            public bool IsPart
            {
                get
                {
                    return char.IsDigit(Letter);
                }
            }

            /// <summary>
            /// Which part it is, from 1
            /// </summary>
            public int Part
            {
                get
                {
                    int number = Letter - '0';
                    return number > MAX_PARTS ? number - MAX_PARTS : number;
                }
            }

            public bool IsMirrored
            {
                get
                {
                    return IsPart && Letter - '0' > MAX_PARTS;
                }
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

        public int CellCount { get; }   //the same as Cells.Count, but quicker, as every organism asks at every step

        /// <summary>
        /// The energy it takes to grow the whole body
        /// </summary>
        public double GrowCost { get; }

        /// <summary>
        /// The energy it takes to grow the cells that a child is born with
        /// </summary>
        public double BirthCost { get; }

        public GeneticCode(string body, Movement movement, int turnSteps, int mutationPercent, Reactions reactions)
        {
            Body = body;
            Movement = movement;
            TurnSteps = turnSteps;
            MutationPercent = mutationPercent;
            Reactions = reactions;
            Cells = Grow(ReadSections(body));
            CellCount = Cells.Count;
            GrowCost = CostOf(Cells);
            BirthCost = CostOf(Cells.Take(Rules.BirthCells));
        }

        /// <summary>
        /// Read a code back from its text, for the Organism Viewer. Histories saved before organisms could see hold only the body.
        /// </summary>
        public static GeneticCode Parse(string text)
        {
            string[] pieces = text.Split(DELIMITER);
            if (pieces.Length == PIECES && Enum.TryParse(pieces[1], out Movement movement) && int.TryParse(pieces[2], out int turnSteps) && int.TryParse(pieces[3], out int mutationPercent))
            {
                return new GeneticCode(pieces[0], movement, turnSteps, mutationPercent, new Reactions(pieces[4]));
            }
            return new GeneticCode(pieces[0], Movement.NONE, 1, MIN_MUTATION_PERCENT, new Reactions(String.Empty));
        }

        public override string ToString()
        {
            return Body + DELIMITER + Movement + DELIMITER + TurnSteps + DELIMITER + MutationPercent + DELIMITER + Reactions;
        }

        private static double CostOf(IEnumerable<GrownCell> cells)
        {
            return cells.Sum(cell => Rules.GrowCost[(int)cell.Type]);
        }

        /// <summary>
        /// The genes of the body, and then those of each part
        /// </summary>
        private static List<List<Gene>> ReadSections(string body)
        {
            return body.Split(PART_DELIMITER).Select(ReadGenes).ToList();
        }

        private static List<Gene> ReadGenes(string section)
        {
            List<Gene> genes = new List<Gene>();
            StringBuilder arrows = new StringBuilder();
            foreach (char character in section)
            {
                if (ARROWS.Contains(character))
                {
                    arrows.Append(character);
                }
                else if (LETTERS.Contains(character) || char.IsDigit(character))
                {
                    genes.Add(new Gene(arrows.ToString(), character));
                    arrows.Clear();
                }
            }
            return genes;
        }

        private static string WriteSections(List<List<Gene>> sections)
        {
            StringBuilder body = new StringBuilder();
            foreach (List<Gene> genes in sections)
            {
                if (body.Length > 0)
                {
                    body.Append(PART_DELIMITER);
                }
                foreach (Gene gene in genes)
                {
                    body.Append(gene.Arrows).Append(gene.Letter);
                }
            }
            return body.ToString();
        }

        private static List<GrownCell> Grow(List<List<Gene>> sections)
        {
            List<GrownCell> cells = new List<GrownCell>();
            GrowSection(sections, 0, 0, 0, false, cells, new HashSet<(int, int)>());
            return cells;
        }

        private static void GrowSection(List<List<Gene>> sections, int section, int x, int y, bool isMirrored, List<GrownCell> cells, HashSet<(int, int)> taken)
        {
            foreach (Gene gene in sections[section])
            {
                if (cells.Count > 0) //the first cell is always at 0,0
                {
                    foreach (char arrow in gene.Arrows)
                    {
                        x += arrow == '>' ? 1 : arrow == '<' ? -1 : 0;
                        y += arrow == 'v' ? 1 : arrow == '^' ? -1 : 0;
                    }
                }
                if (gene.IsPart)
                {
                    if (section == 0 && gene.Part > 0 && gene.Part < sections.Count) //parts do not contain parts
                    {
                        GrowSection(sections, gene.Part, x, y, gene.IsMirrored, cells, taken);
                    }
                    continue;
                }
                GrowCell(gene, x, y, cells, taken);
                if (isMirrored) //straight away, so that the young are as balanced as the old
                {
                    GrowCell(gene, -x, y, cells, taken);
                }
            }
        }

        private static void GrowCell(Gene gene, int x, int y, List<GrownCell> cells, HashSet<(int, int)> taken)
        {
            bool touchesBody = cells.Count == 0 || taken.Contains((x - 1, y)) || taken.Contains((x + 1, y)) || taken.Contains((x, y - 1)) || taken.Contains((x, y + 1));
            if (touchesBody && cells.Count < Rules.MAX_CELLS && taken.Add((x, y)))
            {
                cells.Add(new GrownCell((CellType)LETTERS.IndexOf(gene.Letter), x, y));
            }
        }

        /// <summary>
        /// How many kinds of cell it has
        /// </summary>
        public int KindsOfCell
        {
            get
            {
                return Cells.Select(cell => cell.Type).Distinct().Count();
            }
        }

        /// <summary>
        /// Whether its left and right sides mirror each other. That says little of a body with only a few cells, or one that is a single line.
        /// </summary>
        public bool IsSymmetrical
        {
            get
            {
                const int FEWEST_CELLS = 4;
                int left = Cells.Min(cell => cell.X);
                int right = Cells.Max(cell => cell.X);
                if (Cells.Count < FEWEST_CELLS || left == right)
                {
                    return false;
                }
                HashSet<(CellType, int, int)> cells = Cells.Select(cell => (cell.Type, cell.X, cell.Y)).ToHashSet();
                return Cells.All(cell => cells.Contains((cell.Type, left + right - cell.X, cell.Y)));
            }
        }

        /// <summary>
        /// Whether what it eats, sees and hunts with is nearer to its front than its tails are
        /// </summary>
        public bool HasHead
        {
            get
            {
                IEnumerable<int> tails = Cells.Where(cell => cell.Type == CellType.Tail).Select(cell => cell.Y);
                IEnumerable<int> others = Cells.Where(cell => cell.Type == CellType.Mouth || cell.Type == CellType.Eye || cell.Type == CellType.Spike).Select(cell => cell.Y);
                return tails.Any() && others.Any() && others.Average() < tails.Average(); //the front is row 0 and up
            }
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
            List<List<Gene>> sections = ReadSections(Body);
            if (Chance.Next(0, 100) < Rules.PartPercent && NamePart(sections))
            {
                return WithBody(sections);
            }
            List<Gene> genes = PickSection(sections);
            if (genes != sections[0] && Chance.Next(0, 100) < Rules.OneCopyPercent)
            {
                genes = SplitOffCopy(sections, sections.IndexOf(genes));
            }
            int parts = genes == sections[0] ? sections.Count - 1 : 0; //that a new cell could be instead
            int roll = Chance.Next(0, 100);
            if (roll < 30)
            {
                SwapCell(genes, parts);
            }
            else if (roll < 50)
            {
                return MutateBehaviour();
            }
            else if (roll < 65)
            {
                ChangeArrow(genes, parts);
            }
            else if (roll < 80)
            {
                AddCell(genes, parts);
            }
            else if (roll < 95)
            {
                RemoveCell(genes, parts);
            }
            else if (roll < 99)
            {
                DuplicateSection(genes);
            }
            else
            {
                Mirror(genes);
            }
            return WithBody(sections);
        }

        private GeneticCode WithBody(List<List<Gene>> sections)
        {
            ForgetUnusedParts(sections);
            return new GeneticCode(WriteSections(sections), Movement, TurnSteps, MutationPercent, Reactions);
        }

        /// <summary>
        /// The body or one of its parts, so that every gene has the same chance of changing
        /// </summary>
        private static List<Gene> PickSection(List<List<Gene>> sections)
        {
            int pick = Chance.Next(0, sections.Sum(genes => genes.Count));
            foreach (List<Gene> genes in sections)
            {
                if (pick < genes.Count)
                {
                    return genes;
                }
                pick -= genes.Count;
            }
            return sections[0];
        }

        /// <summary>
        /// Turn a piece of the body into a part. The body grows just as before, but the part can now be used again.
        /// Returns false if that is not possible.
        /// </summary>
        private static bool NamePart(List<List<Gene>> sections)
        {
            List<Gene> body = sections[0];
            int start = Chance.Next(0, body.Count);
            int length = Math.Min(Chance.Next(1, LONGEST_NEW_PART + 1), body.Count - start);
            List<Gene> part = body.GetRange(start, length);
            if (sections.Count > MAX_PARTS || part.Exists(gene => gene.IsPart))
            {
                return false;
            }
            string arrowsToPart = part[0].Arrows;
            part[0] = new Gene(String.Empty, part[0].Letter);
            string arrowsInPart = String.Concat(part.Select(gene => gene.Arrows));
            sections.Add(part);
            body.RemoveRange(start, length);
            body.Insert(start, new Gene(arrowsToPart, (char)('0' + sections.Count - 1)));
            if (start + 1 < body.Count) //the next cell is now placed from where the part began
            {
                body[start + 1] = new Gene(arrowsInPart + body[start + 1].Arrows, body[start + 1].Letter);
            }
            return true;
        }

        /// <summary>
        /// Make one copy of a part into a part of its own, which can then change while the others stay as they are. The body grows just as before.
        /// Returns the genes of the new part, or of the old one if it is only used once or there is no room for another.
        /// </summary>
        private static List<Gene> SplitOffCopy(List<List<Gene>> sections, int part)
        {
            List<Gene> body = sections[0];
            List<int> uses = Enumerable.Range(0, body.Count).Where(i => body[i].IsPart && body[i].Part == part).ToList();
            if (uses.Count < 2 || sections.Count > MAX_PARTS)
            {
                return sections[part];
            }
            int use = uses[Chance.Next(0, uses.Count)];
            List<Gene> copy = new List<Gene>(sections[part]);
            sections.Add(copy);
            int number = sections.Count - 1 + (body[use].IsMirrored ? MAX_PARTS : 0);
            body[use] = new Gene(body[use].Arrows, (char)('0' + number));
            return copy;
        }

        private static void ForgetUnusedParts(List<List<Gene>> sections)
        {
            List<Gene> body = sections[0];
            for (int part = sections.Count - 1; part > 0; part--)
            {
                if (!body.Exists(gene => gene.IsPart && gene.Part == part))
                {
                    sections.RemoveAt(part);
                    for (int i = 0; i < body.Count; i++)
                    {
                        if (body[i].IsPart && body[i].Part > part)
                        {
                            body[i] = new Gene(body[i].Arrows, (char)(body[i].Letter - 1));
                        }
                    }
                }
            }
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

        /// <summary>
        /// Any type of cell, or any of this many parts, either as they are or mirrored
        /// </summary>
        private static char RandomLetter(int parts)
        {
            int types = CanGrowGills ? EVOLVING.Length : EVOLVING.Length - 1;
            int choice = Chance.Next(0, types + (Rules.PartsCanMirror ? 2 * parts : parts));
            if (choice < types)
            {
                return EVOLVING[choice];
            }
            int part = choice - types;
            return (char)('1' + (part < parts ? part : part - parts + MAX_PARTS));
        }

        private static void SwapCell(List<Gene> genes, int parts)
        {
            int index = Chance.Next(0, genes.Count);
            char letter = genes[index].Letter;
            while (letter == genes[index].Letter)
            {
                letter = RandomLetter(parts);
            }
            genes[index] = new Gene(genes[index].Arrows, letter);
        }

        /// <summary>
        /// Turn, add or take away one arrow
        /// </summary>
        private static void ChangeArrow(List<Gene> genes, int parts)
        {
            if (genes.Count == 1)
            {
                AddCell(genes, parts); //there are no arrows yet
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

        private static void AddCell(List<Gene> genes, int parts)
        {
            if (genes.Count >= Rules.MAX_CELLS)
            {
                return;
            }
            int index = Chance.Next(0, genes.Count + 1);
            if (index == 0) //a new first cell, so the old one needs an arrow
            {
                genes[0] = new Gene(RandomArrow().ToString(), genes[0].Letter);
                genes.Insert(0, new Gene(String.Empty, RandomLetter(parts)));
            }
            else
            {
                genes.Insert(index, new Gene(RandomArrow().ToString(), RandomLetter(parts)));
            }
        }

        private static void RemoveCell(List<Gene> genes, int parts)
        {
            if (genes.Count == 1)
            {
                SwapCell(genes, parts); //something has to be left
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
