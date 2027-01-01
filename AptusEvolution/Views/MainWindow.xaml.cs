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
using System.Configuration;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Evolution.Replicator;

namespace Evolution
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private const int CARD_MILLISECONDS = 200;

        private readonly EnvironmentViewModel m_simulator;
        private readonly DispatcherTimer m_timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(CARD_MILLISECONDS) };
        private TreeViewer m_treeViewer;    //null if it is not open

        public MainWindow()
        {
            InitializeComponent();
            m_simulator = (EnvironmentViewModel)DataContext;
            world.Pictures = m_simulator.Pictures;
            world.SelectionChanged += ShowCard;
            jump.Simulator = m_simulator;
            jump.TreeWanted += ShowTree;
            this.sliderFoodExpiry.Value = Convert.ToInt16(ConfigurationManager.AppSettings["FoodExpiryTimeSeconds"]);
            this.sliderFoodRate.Value = Convert.ToInt16(ConfigurationManager.AppSettings["FoodRatePerStep"]);
            this.txtFoodAmtAtStart.Text = Convert.ToString(ConfigurationManager.AppSettings["FoodAmtWhenRun"]);
            this.txtOrganismAmtAtStart.Text = Convert.ToString(ConfigurationManager.AppSettings["OrangismAmtWhenRun"]);
            foreach (CellType type in Enum.GetValues<CellType>().Where(type => type != CellType.Plain)) //those are only found in old histories
            {
                AddToKey(type);
            }
            AddWay(WayOfLife.Plant, nameof(EnvironmentViewModel.Plants), "Live mostly on light");
            AddWay(WayOfLife.Ventling, nameof(EnvironmentViewModel.Ventlings), "Live mostly on the warmth of vents");
            AddWay(WayOfLife.Scavenger, nameof(EnvironmentViewModel.Scavengers), "Live mostly on what the dead leave behind");
            AddWay(WayOfLife.Grazer, nameof(EnvironmentViewModel.Grazers), "Live mostly on the leaves and gills of others");
            AddWay(WayOfLife.Hunter, nameof(EnvironmentViewModel.Hunters), "Live mostly on what their spikes destroy");
            m_timer.Tick += (sender, e) => Refresh();
            m_timer.Start();
        }

        private void AddToKey(CellType type)
        {
            BodyPicture picture = new BodyPicture { Width = 34, Height = 34, LargestCell = 17 };
            picture.Show(GeneticCode.Parse((type == CellType.Gill ? 'G' : "LMTSHE"[(int)type]).ToString()));
            StackPanel entry = new StackPanel { Orientation = Orientation.Horizontal, Width = 78 };
            entry.Children.Add(picture);
            entry.Children.Add(new TextBlock { Text = type.ToString(), VerticalAlignment = VerticalAlignment.Center });
            key.Children.Add(entry);
        }

        private void AddWay(WayOfLife way, string count, string meaning)
        {
            TextBlock number = new TextBlock { FontSize = 20, FontWeight = FontWeights.SemiBold };
            number.SetBinding(TextBlock.TextProperty, new Binding(count) { StringFormat = "N0" });
            StackPanel name = new StackPanel { Orientation = Orientation.Horizontal };
            name.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = Colours.BrushOf(way), Margin = new Thickness(0, 2, 6, 0) });
            name.Children.Add(new TextBlock { Text = way + "s", FontSize = 12, Foreground = (Brush)FindResource("Quiet") });
            StackPanel entry = new StackPanel { Width = 102, ToolTip = meaning, Background = Brushes.Transparent };
            entry.Children.Add(number);
            entry.Children.Add(name);
            ways.Children.Add(entry);
        }

        private void Refresh()
        {
            whole.Visibility = world.IsWhole ? Visibility.Collapsed : Visibility.Visible;
            hint.Visibility = m_simulator.State == EnvironmentViewModel.STATE.RESET ? Visibility.Visible : Visibility.Collapsed;
            jumpAhead.IsEnabled = m_simulator.JumpEnabled;
            jump.Refresh();
            bool isJumping = m_simulator.State == EnvironmentViewModel.STATE.JUMPING;
            world.Visibility = zoom.Visibility = isJumping ? Visibility.Hidden : Visibility.Visible; //it only draws while it can be seen
            ShowCard();
            if (isJumping)
            {
                card.Visibility = Visibility.Collapsed;
            }
        }

        private void JumpAhead_Click(object sender, RoutedEventArgs e)
        {
            jump.Choose();
        }

        /// <summary>
        /// Describe the organism that was clicked
        /// </summary>
        private void ShowCard()
        {
            Organism organism = world.Selected;
            card.Visibility = organism == null ? Visibility.Collapsed : Visibility.Visible;
            if (organism == null)
            {
                return;
            }
            //It is to the right of the details, if those are open
            card.Margin = new Thickness(showDetails.IsChecked == true ? 302 : 16, 16, 16, 16);

            bool isAlive = world.IsSelectedAlive;
            int cells = organism.GeneticCode.Cells.Count;
            cardBody.Show(organism.GeneticCode, organism.Species.Hue, isAlive ? world.SelectedGrown : BodyArt.ALL_CELLS);
            cardTitle.Text = organism.WayOfLife.ToString();
            string body = world.SelectedCellCount < cells && isAlive ? $"{world.SelectedCellCount} of its {cells} cells" : cells == 1 ? "1 cell" : $"{cells} cells";
            string state = isAlive ? $"{organism.Age:N0} steps old, with {organism.Energy:F1} energy" : "It has died";
            string sight = organism.CanSeeAndMove && organism.GeneticCode.Reactions.Count > 0 ? $"\nIt would {organism.GeneticCode.Reactions.Describe()}" : "";
            cardText.Text = $"{body}, generation {organism.GenerationCount:N0}\n{state}\nGives each child about {organism.Care * organism.GeneticCode.BirthCost:F1} energy\n{organism.Species.Alive:N0} alive with this body{sight}\nCode: {organism.GeneticCode.Body}";
        }

        private void LetGo_Click(object sender, RoutedEventArgs e)
        {
            world.Select(null);
        }

        private void Whole_Click(object sender, RoutedEventArgs e)
        {
            world.ShowWhole();
            Refresh();
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            world.ZoomMiddle(1.6);
            Refresh();
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            world.ZoomMiddle(1 / 1.6);
            Refresh();
        }

        private void TreeOfLife_Click(object sender, RoutedEventArgs e)
        {
            ShowTree();
        }

        private void ShowTree()
        {
            if (m_treeViewer == null)
            {
                m_treeViewer = new TreeViewer(m_simulator);
                m_treeViewer.Closed += (viewer, args) => m_treeViewer = null;
                m_treeViewer.Show();
            }
            m_treeViewer.Activate();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            m_timer.Stop();
            world.Close();
            m_treeViewer?.Close();
        }
    }
}
