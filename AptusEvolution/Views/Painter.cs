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
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Evolution
{
    /// <summary>
    /// Paints many small things onto a clear picture, quickly. First list them all, in order from the back, then paint. All sizes are in pixels.
    /// </summary>
    public class Painter
    {
        public const int FULL_LIGHT = 256;

        private struct Item
        {
            public Sprite Sprite;       //null for a dot or a ring
            public float X, Y;          //its middle, or for a sprite, its origin
            public float Radius;
            public float Thickness;     //0 for a dot
            public float Cos, Sin;
            public float Shrink;        //sprite pixels for each pixel painted
            public int Top, Bottom;     //rows it may touch
            public int Colour;
            public int Light;
        }

        private readonly List<Item> m_items = new List<Item>();

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int[] Pixels { get; private set; } = new int[0];     //colours are already multiplied by how solid they are

        public void Start(int width, int height)
        {
            if (Width != width || Height != height)
            {
                Width = width;
                Height = height;
                Pixels = new int[width * height];
            }
            m_items.Clear();
        }

        public void AddDot(double x, double y, double radius, int colour, int light)
        {
            Add(new Item { X = (float)x, Y = (float)y, Radius = (float)radius, Colour = colour, Light = light }, radius + 1);
        }

        public void AddRing(double x, double y, double radius, double thickness, int colour)
        {
            Add(new Item { X = (float)x, Y = (float)y, Radius = (float)radius, Thickness = (float)thickness, Colour = colour, Light = FULL_LIGHT }, radius + thickness);
        }

        /// <param name="angle">turned this far to the right</param>
        /// <param name="scale">pixels for each cell</param>
        /// <param name="light">out of FULL_LIGHT</param>
        public void AddSprite(Sprite sprite, double x, double y, double angle, double scale, int light)
        {
            double shrink = sprite.CellSize / scale;
            double across = Math.Max(sprite.OriginX, sprite.Width - sprite.OriginX);
            double down = Math.Max(sprite.OriginY, sprite.Height - sprite.OriginY);
            Add(new Item
            {
                Sprite = sprite,
                X = (float)x,
                Y = (float)y,
                Cos = (float)Math.Cos(angle),
                Sin = (float)Math.Sin(angle),
                Shrink = (float)shrink,
                Light = light
            }, Math.Sqrt(across * across + down * down) / shrink + 1);
        }

        private void Add(Item item, double reach)
        {
            item.Top = Math.Max(0, (int)Math.Floor(item.Y - reach));
            item.Bottom = Math.Min(Height - 1, (int)Math.Ceiling(item.Y + reach));
            if (item.Top <= item.Bottom && item.X + reach >= 0 && item.X - reach <= Width)
            {
                m_items.Add(item);
            }
        }

        /// <summary>
        /// Several threads share this, each with its own rows, so everything is still painted in order
        /// </summary>
        public void Paint()
        {
            int bands = Math.Clamp(System.Environment.ProcessorCount / 2, 1, 8);
            Parallel.For(0, bands, band =>
            {
                int top = Height * band / bands;
                int bottom = Height * (band + 1) / bands - 1;
                Array.Clear(Pixels, top * Width, (bottom - top + 1) * Width);
                foreach (Item item in m_items)
                {
                    int from = Math.Max(top, item.Top);
                    int to = Math.Min(bottom, item.Bottom);
                    if (from > to)
                    {
                        continue;
                    }
                    if (item.Sprite != null)
                    {
                        PaintSprite(item, from, to);
                    }
                    else
                    {
                        PaintDot(item, from, to);
                    }
                }
            });
        }

        private void PaintDot(in Item item, int from, int to)
        {
            float reach = item.Radius + item.Thickness + 0.5f;
            int left = Math.Max(0, (int)(item.X - reach));
            int right = Math.Min(Width - 1, (int)(item.X + reach));
            int colour = Dim(item.Colour | unchecked((int)0xFF000000), item.Light);
            for (int y = from; y <= to; y++)
            {
                float down = y + 0.5f - item.Y;
                for (int x = left; x <= right; x++)
                {
                    float across = x + 0.5f - item.X;
                    float distance = MathF.Sqrt(across * across + down * down);
                    float solid = item.Thickness > 0 ? item.Thickness / 2 + 0.5f - MathF.Abs(distance - item.Radius) : item.Radius + 0.5f - distance;
                    if (solid > 0)
                    {
                        Cover(ref Pixels[y * Width + x], solid >= 1 ? colour : Scale(colour, (int)(solid * 256)));
                    }
                }
            }
        }

        private void PaintSprite(in Item item, int from, int to)
        {
            Sprite sprite = item.Sprite;
            float stepU = item.Cos * item.Shrink;
            float stepV = -item.Sin * item.Shrink;
            for (int y = from; y <= to; y++)
            {
                //Where in the sprite the first pixel of this row is, and then only the part of the row that is within it
                float down = y + 0.5f - item.Y;
                float across = 0.5f - item.X;
                float u = (across * item.Cos + down * item.Sin) * item.Shrink + (float)sprite.OriginX - 0.5f;
                float v = (-across * item.Sin + down * item.Cos) * item.Shrink + (float)sprite.OriginY - 0.5f;
                float first = 0;
                float last = Width - 1;
                Narrow(u, stepU, sprite.Width - 1, ref first, ref last);
                Narrow(v, stepV, sprite.Height - 1, ref first, ref last);
                int right = (int)MathF.Floor(last);
                for (int x = (int)MathF.Ceiling(first); x <= right; x++)
                {
                    float spriteX = u + x * stepU;
                    float spriteY = v + x * stepV;
                    int column = Math.Clamp((int)spriteX, 0, sprite.Width - 2);
                    int row = Math.Clamp((int)spriteY, 0, sprite.Height - 2);
                    int place = row * sprite.Width + column;
                    int[] pixels = sprite.Pixels;
                    int topLeft = pixels[place], topRight = pixels[place + 1], bottomLeft = pixels[place + sprite.Width], bottomRight = pixels[place + sprite.Width + 1];
                    if ((topLeft | topRight | bottomLeft | bottomRight) == 0)
                    {
                        continue;
                    }
                    int shareX = Math.Clamp((int)((spriteX - column) * 256), 0, 256);
                    int shareY = Math.Clamp((int)((spriteY - row) * 256), 0, 256);
                    int colour = Blend(Blend(topLeft, topRight, shareX), Blend(bottomLeft, bottomRight, shareX), shareY);
                    Cover(ref Pixels[y * Width + x], Dim(colour, item.Light));
                }
            }
        }

        /// <summary>
        /// Keep only the pixels for which start + step * x is from 0 to the limit
        /// </summary>
        private static void Narrow(float start, float step, float limit, ref float first, ref float last)
        {
            if (MathF.Abs(step) < 1e-6f)
            {
                if (start < 0 || start > limit)
                {
                    last = -1;
                }
                return;
            }
            float one = -start / step;
            float other = (limit - start) / step;
            first = MathF.Max(first, MathF.Min(one, other));
            last = MathF.Min(last, MathF.Max(one, other));
        }

        //Two colours at a time are worked out in each number, as there is a spare byte beside each
        private static int Scale(int colour, int share)
        {
            uint even = ((uint)colour & 0x00FF00FF) * (uint)share >> 8 & 0x00FF00FF;
            uint odd = ((uint)colour >> 8 & 0x00FF00FF) * (uint)share & 0xFF00FF00;
            return (int)(even | odd);
        }

        private static int Blend(int from, int to, int share)
        {
            return Scale(from, 256 - share) + Scale(to, share);
        }

        /// <summary>
        /// Darker, but just as solid
        /// </summary>
        private static int Dim(int colour, int light)
        {
            return light >= FULL_LIGHT ? colour : (int)((uint)Scale(colour, light) & 0x00FFFFFF | (uint)colour & 0xFF000000);
        }

        private static void Cover(ref int pixel, int colour)
        {
            int solid = (int)((uint)colour >> 24);
            pixel = solid == 255 || pixel == 0 ? colour : colour + Scale(pixel, 256 - solid - (solid >> 7));
        }
    }
}
