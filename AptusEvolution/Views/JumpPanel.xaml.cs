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
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Evolution
{
    /// <summary>
    /// Interaction logic for JumpPanel.xaml: how far to jump, how it is going, and then what has changed
    /// </summary>
    public partial class JumpPanel : UserControl
    {
        private bool m_isChoosing;

        public EnvironmentViewModel Simulator { get; set; }
        public event Action TreeWanted;

        public JumpPanel()
        {
            InitializeComponent();
            Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Ask how far to go
        /// </summary>
        public void Choose()
        {
            Simulator.CloseJump();
            m_isChoosing = true;
            Refresh();
        }

        /// <summary>
        /// Call this every so often
        /// </summary>
        public void Refresh()
        {
            Jump jump = Simulator.Jump;
            bool isJumping = Simulator.State == EnvironmentViewModel.STATE.JUMPING;
            m_isChoosing &= Simulator.JumpEnabled;
            Visibility = Shown(m_isChoosing || jump != null || isJumping);
            if (Visibility != Visibility.Visible)
            {
                return;
            }
            bool isOver = jump?.IsOver == true;
            choices.Visibility = Shown(m_isChoosing);
            progress.Visibility = stop.Visibility = Shown(!m_isChoosing && !isOver);
            changes.Visibility = tree.Visibility = watch.Visibility = Shown(isOver);
            chart.Visibility = Shown(!m_isChoosing);
            chart.Show(jump);
            if (m_isChoosing)
            {
                title.Text = "Jump ahead";
                explanation.Text = "Nothing is drawn on the way, so that life can evolve as fast as this computer allows. At normal speed, a million steps would take over four hours.";
            }
            else if (isOver)
            {
                Describe(jump);
            }
            else
            {
                double share = jump == null ? 0 : (double)jump.StepsDone / jump.Steps;
                title.Text = "Jumping ahead";
                explanation.Text = jump == null ? "Starting" : $"{jump.StepsDone:N0} of {jump.Steps:N0} steps. {Describe(jump.TimeLeft)}";
                bar.Width = progress.ActualWidth * Math.Min(1, share);
            }
        }

        private static Visibility Shown(bool isShown)
        {
            return isShown ? Visibility.Visible : Visibility.Collapsed;
        }

        private static string Describe(TimeSpan? left)
        {
            const double SECONDS = 60;
            return left == null ? "" : left.Value.TotalSeconds < SECONDS ? "Less than a minute left" : $"About {Count((int)Math.Ceiling(left.Value.TotalMinutes), "minute")} left";
        }

        private static string Count(int count, string name)
        {
            return $"{count:N0} {name}{(count == 1 ? "" : "s")}";
        }

        private void Describe(Jump jump)
        {
            Species species = jump.After.MostComplex;
            GeneticCode code = species.GeneticCode;
            int stillCommon = jump.Before.Common.Count(jump.After.Common.Contains);
            int arose = jump.After.Common.Count(common => common.FirstStep > jump.Before.Step);
            title.Text = $"{jump.StepsDone:N0} steps later";
            explanation.Text = jump.StepsDone < jump.Steps ? $"Stopped early, out of {jump.Steps:N0}." : $"The world is now {jump.After.Step:N0} steps old.";
            body.Show(code, species.Hue);
            story.Text = $"The most complex common body has {Count(code.KindsOfCell, "kind")} of cell, and {Count(code.CellCount, "cell")} in all.\n" +
                $"An average body has {jump.After.KindsOfCell:F1} kinds of cell. Before, it had {jump.Before.KindsOfCell:F1}.\n" +
                $"{jump.After.Common.Count:N0} species are common, and {arose:N0} of them arose on the way.\nCommon before: {jump.Before.Common.Count:N0}. Still common: {stillCommon:N0}.";
        }

        private void Go_Click(object sender, RoutedEventArgs e)
        {
            m_isChoosing = false;
            Simulator.JumpAhead(Convert.ToInt64(((Button)sender).Tag));
            Refresh();
        }

        private void Stop_Click(object sender, RoutedEventArgs e)
        {
            Simulator.StopJump();
        }

        private void Tree_Click(object sender, RoutedEventArgs e)
        {
            TreeWanted?.Invoke();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            m_isChoosing = false;
            Simulator.CloseJump();
            Refresh();
        }
    }
}
