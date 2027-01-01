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

using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Evolution
{
    public class EvolutionCanvas : Canvas
    {
        public class MyRect
        {
            public Rect Rect;
            public Brush Brush;
        }

        //Used by the Organism Viewer, which shows only a few cells
        public IList<MyRect> rects = new List<MyRect>();

        //Used by the main window. Drawing the whole world as one picture is far quicker than drawing each cell
        private WriteableBitmap m_picture;

        public EvolutionCanvas()
        {
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); //keep the squares sharp when enlarged
        }

        public void ShowPicture(int[] pixels, int width, int height)
        {
            if (m_picture == null || m_picture.PixelWidth != width || m_picture.PixelHeight != height)
            {
                m_picture = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr32, null);
            }
            m_picture.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
            InvalidateVisual();
        }

        public void Clear()
        {
            m_picture = null;
            rects.Clear();
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if (m_picture != null)
            {
                dc.DrawImage(m_picture, new Rect(0, 0, m_picture.PixelWidth, m_picture.PixelHeight));
            }
            foreach (MyRect rect in rects)
            {
                dc.DrawRectangle(rect.Brush, null, rect.Rect);
            }
        }
    }
}
