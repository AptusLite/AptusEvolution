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
using Evolution.World;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Evolution
{
    /// <summary>
    /// Shows the tree of life as it grows. It can stay open while the world runs, as it only looks.
    /// </summary>
    public partial class TreeViewer : Window
    {
        private const int UPDATE_MILLISECONDS = 1000;
        private const int ANCESTOR_WIDTH = 74;
        private const int MOST_ANCESTORS = 300; //to picture, so that a very long line does not slow the window down

        private readonly EnvironmentViewModel m_simulator;
        private readonly DispatcherTimer m_timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(UPDATE_MILLISECONDS) };
        private EnvironmentViewModel.TreeView m_view;
        private Species m_selected;
        private Species m_pointedAt;
        private Species m_ancestryShown;
        private bool m_isLooking;
        private bool m_shouldLookAgain;

        public TreeViewer(EnvironmentViewModel simulator)
        {
            m_simulator = simulator;
            InitializeComponent();
            foreach (WayOfLife way in Enum.GetValues<WayOfLife>())
            {
                key.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = Colours.BrushOf(way), Margin = new Thickness(14, 0, 5, 0) });
                key.Children.Add(new TextBlock { Text = way.ToString(), VerticalAlignment = VerticalAlignment.Center });
            }
            tree.PointedAt += branch =>
            {
                m_pointedAt = branch?.Species;
                ShowDetails();
            };
            tree.Clicked += branch =>
            {
                m_selected = branch?.Species == m_selected ? null : branch?.Species; //a second click lets go of it
                ShowTree();
            };
            m_timer.Tick += (sender, e) => Look();
            m_timer.Start();
            Loaded += (sender, e) => Look();
            Closed += (sender, e) => m_timer.Stop();
        }

        private int AtLeast
        {
            get
            {
                return (int)sliderAtLeast.Value;
            }
        }

        /// <summary>
        /// Look at the tree again. That is done off the window's thread, as it has to wait for the world to finish a step.
        /// </summary>
        private async void Look()
        {
            if (m_isLooking)
            {
                m_shouldLookAgain = true;
                return;
            }
            m_isLooking = true;
            do
            {
                m_shouldLookAgain = false;
                int atLeast = AtLeast;
                bool isLivingOnly = checkLivingOnly.IsChecked == true;
                EnvironmentViewModel.TreeView view = await Task.Run(() => m_simulator.LookAtTree(atLeast, isLivingOnly));
                if (view?.Tree != m_view?.Tree) //a new world
                {
                    m_selected = m_pointedAt = null;
                }
                m_view = view;
            }
            while (m_shouldLookAgain);
            m_isLooking = false;
            ShowTree();
        }

        private void ShowTree()
        {
            atLeastText.Text = $"Species that reached {AtLeast} alive: {m_view?.Rows.Count ?? 0}";
            nothingYet.Text = m_view == null ? "Press Start in the main window, and life's history will be drawn here"
                : m_view.Rows.Count == 0 ? "No species has had that many alive yet" : "";
            tree.Show(m_view?.Rows ?? new List<TreeOfLife.Branch>(), m_view?.Step ?? 1, m_selected);
            ShowDetails();
        }

        private void ShowDetails()
        {
            Species species = m_pointedAt ?? m_selected;
            TreeOfLife.Branch branch = m_view?.Rows.FirstOrDefault(row => row.Species == species);
            body.Show(species?.GeneticCode, species?.Hue ?? 0);
            if (branch != null)
            {
                string lived = branch.Alive > 0 ? $"Appeared at step {species.FirstStep:N0}. {branch.Alive} alive now" : $"Lived from step {species.FirstStep:N0} to {branch.LastStep:N0}";
                details.Text = $"{branch.WayOfLife}, {species.GeneticCode.Cells.Count} cells\n{lived}\nMost ever alive: {branch.MostAlive}\n" +
                    $"Code: {species.GeneticCode}";
            }
            else
            {
                details.Text = species != null ? $"Code: {species.GeneticCode}" : "Point at a line to see that species. Click it to light up its ancestors.";
            }
            ShowAncestry(species);
        }

        /// <summary>
        /// A picture of every ancestor, including those too rare to be in the tree. Each is one mutation from the next.
        /// </summary>
        private void ShowAncestry(Species species)
        {
            if (species == m_ancestryShown)
            {
                return;
            }
            m_ancestryShown = species;
            ancestry.Children.Clear();
            ancestryText.Text = "";
            if (species == null)
            {
                return;
            }
            List<Species> line = new List<Species>();
            for (Species ancestor = species; ancestor != null; ancestor = ancestor.Parent)
            {
                line.Add(ancestor);
            }
            line.Reverse();
            ancestryText.Text = line.Count == 1 ? "This is where it all began" : $"How it came to be, one change of body at a time. New cells are circled, and lost ones are hollow ({line.Count - 1:N0} changes" +
                (line.Count > MOST_ANCESTORS ? $", the last {MOST_ANCESTORS} shown):" : "):");
            foreach (Species ancestor in line.TakeLast(MOST_ANCESTORS))
            {
                BodyPicture picture = new BodyPicture { Width = ANCESTOR_WIDTH, LargestCell = 14, ToolTip = $"Step {ancestor.FirstStep:N0}:  {ancestor.GeneticCode.Body}" };
                picture.Show(ancestor.GeneticCode, ancestor.Hue, BodyArt.ALL_CELLS, ancestor.Parent?.GeneticCode);
                ancestry.Children.Add(picture);
            }
            ancestryScroll.ScrollToRightEnd();
        }

        private void Options_Changed(object sender, RoutedEventArgs e)
        {
            if (IsInitialized)
            {
                Look();
            }
        }

        private void Stretch_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsInitialized || scroll.ViewportWidth <= 0)
            {
                return;
            }
            double middle = (scroll.HorizontalOffset + scroll.ViewportWidth / 2) / scroll.ExtentWidth; //stays in the middle
            tree.Width = scroll.ViewportWidth * sliderStretch.Value;
            scroll.ScrollToHorizontalOffset(middle * tree.Width - scroll.ViewportWidth / 2);
        }

        private void Scroll_Changed(object sender, ScrollChangedEventArgs e)
        {
            if (e.ViewportWidthChange != 0)
            {
                tree.Width = scroll.ViewportWidth * sliderStretch.Value;
            }
            tree.MinHeight = scroll.ViewportHeight;
            tree.SetVisible(new Rect(scroll.HorizontalOffset, scroll.VerticalOffset, scroll.ViewportWidth, scroll.ViewportHeight));
        }
    }
}
