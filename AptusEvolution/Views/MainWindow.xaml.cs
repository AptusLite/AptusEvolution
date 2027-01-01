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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Evolution.Replicator;

namespace Evolution
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            EnvironmentViewModel.ClearCanvasUIThread = new Action(ClearCanvasUIThread);
            EnvironmentViewModel.ShowPictureUIThread = new Action<int[], int, int>(this.ShowPicture);
            EnvironmentViewModel.SetPetriDishSize = new Action<double, double>(this.UpdatePetriDish);
            EnvironmentViewModel.SetCanvas = this.canvas;
            petridish.Width = Convert.ToInt16(ConfigurationManager.AppSettings["WorldWidth"]);
            petridish.Height = Convert.ToInt16(ConfigurationManager.AppSettings["WorldHeight"]);
            petridish.BorderThickness = new Thickness(Convert.ToInt16(ConfigurationManager.AppSettings["PetriDishBorderThickness"]));
            this.sliderFoodExpiry.Value = Convert.ToInt16(ConfigurationManager.AppSettings["FoodExpiryTimeSeconds"]);
            this.sliderFoodRate.Value = Convert.ToInt16(ConfigurationManager.AppSettings["FoodRatePerStep"]);
            this.txtFoodAmtAtStart.Text = Convert.ToString(ConfigurationManager.AppSettings["FoodAmtWhenRun"]);
            this.txtOrganismAmtAtStart.Text = Convert.ToString(ConfigurationManager.AppSettings["OrangismAmtWhenRun"]);
            foreach (CellType type in Enum.GetValues<CellType>())
            {
                if (type != CellType.Plain) //only found in old histories
                {
                    AddToKey(type.ToString(), Colours.BrushOf(type));
                }
            }
            AddToKey("Food", Colours.BrushOf(Colours.FOOD));
        }

        private void AddToKey(string name, Brush colour)
        {
            key.Children.Add(new Rectangle { Width = 10, Height = 10, Fill = colour, Margin = new Thickness(14, 0, 5, 0) });
            key.Children.Add(new TextBlock { Text = name, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });
        }

        public void UpdateUiThread()
        {
            canvas.InvalidateVisual();
        }

        public void ClearCanvasUIThread()
        {
            void action()
            {
                canvas.Clear();
            }
            this.Dispatcher.Invoke(action);
        }

        public void UpdatePetriDishSize(double x, double y)
        {
            petridish.Width = x;
            petridish.Height = y;
            UpdateUiThread();
        }

        private void ShowPicture(int[] pixels, int width, int height)
        {
            this.Dispatcher.Invoke(() => canvas.ShowPicture(pixels, width, height));
        }

        private void UpdatePetriDish(double x, double y)
        {
            this.Dispatcher.Invoke(new Action<double, double>(UpdatePetriDishSize), x, y);
        }

        private TreeViewer m_treeViewer;    //null if it is not open

        private void TreeOfLife_Click(object sender, RoutedEventArgs e)
        {
            if (m_treeViewer == null)
            {
                m_treeViewer = new TreeViewer((EnvironmentViewModel)DataContext);
                m_treeViewer.Closed += (viewer, args) => m_treeViewer = null;
                m_treeViewer.Show();
            }
            m_treeViewer.Activate();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            m_treeViewer?.Close();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}