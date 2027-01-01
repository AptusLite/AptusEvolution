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
    /// Where there is water, and where there is rock. Rock is just like the edge of the world: nothing can pass through it. Light and warmth stop at it too.
    /// Nothing says who should live where, but the shallows, the ledges and the dark places below them all ask for something different.
    /// </summary>
    public class Terrain
    {
        private const int COLUMNS_FOR_EACH_LEDGE = 100;
        private const double FLOOR = 0.11;              //how far up the sea floor comes on average, as a share of the height
        private const double HILLS = 0.08;              //how much it rises and falls
        private const double HIGHEST_LEDGE = 0.07;      //how far down these are, likewise
        private const double LOWEST_LEDGE = 0.48;

        //Cells and food can be in rows and columns from 1 to one less than these
        public int Width { get; }
        public int Height { get; }

        private readonly int m_stride;
        private readonly bool[] m_isRock;
        private readonly int[] m_firstRock;     //in each column. Light reaches only the rows above it
        private readonly int[] m_floor;         //the last open row in each column, just above the sea floor
        private readonly double[] m_vents;      //how much warmth rises in each column, as a share of the most from one vent
        private readonly double[] m_warmth;     //in each square, likewise, if no gill is in the way

        public bool HasVents { get; }

        /// <param name="seed">the same seed gives the same rock. This does not use Chance, so that open water has the same history whether or not there could be rock</param>
        public Terrain(int width, int height, bool hasRock, int seed, bool hasVents = false)
        {
            Width = width;
            Height = height;
            m_stride = width + 1;
            m_isRock = new bool[m_stride * (height + 1)];
            m_firstRock = new int[m_stride];
            if (hasRock)
            {
                Random random = new Random(seed);
                RaiseFloor(random);
                for (int i = 0; i < width / COLUMNS_FOR_EACH_LEDGE; i++)
                {
                    AddLedge(random);
                }
            }
            for (int x = 0; x < m_stride; x++)
            {
                int y = 1;
                while (y < height && !m_isRock[y * m_stride + x])
                {
                    y++;
                }
                m_firstRock[x] = y;
            }
            m_floor = new int[m_stride];
            for (int x = 1; x < width; x++)
            {
                m_floor[x] = height - 1;
                while (m_floor[x] > 1 && !IsOpen(x, m_floor[x]))
                {
                    m_floor[x]--;
                }
            }
            m_vents = new double[m_stride];
            m_warmth = new double[m_isRock.Length];
            HasVents = hasVents;
            if (hasVents)
            {
                AddVents(new Random(seed * 31 + 7)); //not the one used above, so that there is the same rock with or without vents
            }
        }

        /// <summary>
        /// Each part of the sea floor has one vent, somewhere near its middle. Warm water rises from it, and cools on the way.
        /// </summary>
        private void AddVents(Random random)
        {
            int count = Math.Max(1, Width / Rules.ColumnsForEachVent);
            for (int i = 0; i < count; i++)
            {
                int middle = (int)(Width * (i + 0.15 + 0.7 * random.NextDouble()) / count);
                for (int x = Math.Max(1, middle - Rules.VentReach); x <= Math.Min(Width - 1, middle + Rules.VentReach); x++)
                {
                    double off = (double)(x - middle) / Rules.VentReach;
                    m_vents[x] += 1 - off * off;
                }
            }
            for (int x = 1; x < Width; x++)
            {
                for (int y = m_floor[x]; y > 0 && IsOpen(x, y); y--)
                {
                    m_warmth[y * m_stride + x] = m_vents[x] * Math.Pow(2, -(m_floor[x] - y) / Rules.WarmthHalvesEvery);
                }
            }
        }

        /// <summary>
        /// How warm the water is, as a share of the most from one vent, if no gill is in the way
        /// </summary>
        public double WarmthAt(int x, int y)
        {
            return m_warmth[y * m_stride + x];
        }

        /// <summary>
        /// How much warmth rises from the floor of a column, as the same kind of share
        /// </summary>
        public double VentAt(int x)
        {
            return m_vents[x];
        }

        /// <summary>
        /// The last open row in a column, just above the sea floor
        /// </summary>
        public int Floor(int x)
        {
            return m_floor[x];
        }

        private void RaiseFloor(Random random)
        {
            const int WAVES = 4;
            double[] starts = new double[WAVES];
            for (int i = 0; i < WAVES; i++)
            {
                starts[i] = random.NextDouble() * 2 * Math.PI;
            }
            for (int x = 1; x < Width; x++)
            {
                double hill = 0;
                for (int i = 0; i < WAVES; i++)
                {
                    hill += Math.Sin(x * (i + 1) / 70.0 + starts[i]) / (i + 1) / 2;
                }
                for (int y = Math.Max(1, (int)(Height * (1 - FLOOR - HILLS * hill))); y < Height; y++)
                {
                    m_isRock[y * m_stride + x] = true;
                }
            }
        }

        /// <summary>
        /// A flat, uneven rock, which can also end up joined to another
        /// </summary>
        private void AddLedge(Random random)
        {
            const int ROWS_LEFT_OPEN = 4;   //at the surface
            int middleX = random.Next(Width);
            double middleY = Height * (HIGHEST_LEDGE + (LOWEST_LEDGE - HIGHEST_LEDGE) * random.NextDouble());
            int across = random.Next(5, 17);
            int down = random.Next(3, 7);
            double turn = random.NextDouble() * 2 * Math.PI;
            for (int y = Math.Max(ROWS_LEFT_OPEN + 1, (int)middleY - down - 3); y <= Math.Min(Height - 1, middleY + down + 3); y++)
            {
                for (int x = Math.Max(1, middleX - across - 5); x <= Math.Min(Width - 1, middleX + across + 5); x++)
                {
                    double right = (double)(x - middleX) / across;
                    double below = (y - middleY) / down;
                    double angle = Math.Atan2(below, right);
                    double edge = 1 + 0.18 * Math.Sin(3 * angle + turn) + 0.1 * Math.Sin(7 * angle + 2 * turn);
                    if (Math.Sqrt(right * right + below * below) < edge)
                    {
                        m_isRock[y * m_stride + x] = true;
                    }
                }
            }
        }

        /// <summary>
        /// Whether something could be here: in the world, and not in rock
        /// </summary>
        public bool IsOpen(int x, int y)
        {
            return x > 0 && y > 0 && x < Width && y < Height && !m_isRock[y * m_stride + x];
        }

        /// <summary>
        /// Whether light reaches this far down, if no leaf is in the way
        /// </summary>
        public bool IsLit(int x, int y)
        {
            return y < m_firstRock[x];
        }

        /// <summary>
        /// The highest row of rock in a column, or the height of the world if there is none
        /// </summary>
        public int FirstRock(int x)
        {
            return m_firstRock[x];
        }

        /// <summary>
        /// Whether there is no rock on the straight line between two squares
        /// </summary>
        public bool IsClearBetween(int x, int y, int otherX, int otherY)
        {
            int squares = Math.Max(Math.Abs(otherX - x), Math.Abs(otherY - y));
            for (int i = 1; i < squares; i++)
            {
                if (!IsOpen(x + (int)Math.Round((double)(otherX - x) * i / squares), y + (int)Math.Round((double)(otherY - y) * i / squares)))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
