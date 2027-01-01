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
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Threading;
using Evolution.World;
using System.Configuration;
using System.Windows.Input;
using Evolution.Commands;
using ClockTimer = System.Timers;
using System.Diagnostics;
using Evolution.Sound;

namespace Evolution
{
    public class EnvironmentViewModel : INotifyPropertyChanged
    {
        public enum STATE { RESET, RUNNING, PAUSED, EXTINCT, FASTFORWARD, JUMPING};

        private Task m_run = Task.CompletedTask;

        public int PetriDishBorderThickness { get; } = Convert.ToInt16(ConfigurationManager.AppSettings["PetriDishBorderThickness"]);

        public event PropertyChangedEventHandler PropertyChanged;

        private World.Environment SimulationEnvironment { get; set; }
        private ClockTimer.Timer m_stopWatch;

        public static  int RunningFPSCounter { get; set; } //This is current running caculated frames per second, esentially equivalent to steps per second
        public PictureExchange Pictures { get; } = new PictureExchange();   //for the window to draw

        private const int FAST_FORWARD_UPDATE_MILLISECONDS = 100;
        private const int CENSUS_MILLISECONDS = 250;    //any faster is hard to read
        private readonly object m_lockStateObject = new object();
        private readonly object m_lockWorld = new object();     //held during a step, and while looking at the tree of life

        public record TreeView(TreeOfLife Tree, IReadOnlyList<TreeOfLife.Branch> Rows, long Step);


        //constructor
        public EnvironmentViewModel() { Sound = true; }

        //Actions
        private ICommand _startSimulator = null;
        public ICommand StartSimulatorCommand
        {
            get
            {
                if (_startSimulator == null)
                {
                    _startSimulator = new RelayCommand(
                        p => this.StartRun(),
                        p => this.ReturnTrue());
                }
                return _startSimulator;
            }
        }

        private ICommand _resetSimulator = null;
        public ICommand ResetSimulatorCommand
        {
            get
            {
                if (_resetSimulator == null)
                {
                    _resetSimulator = new RelayCommand(
                        p => this.Reset(),
                        p => this.CanReset());
                }
                return _resetSimulator;
            }
        }

        private ICommand _newWorld = null;
        public ICommand NewWorldCommand
        {
            get
            {
                if (_newWorld == null)
                {
                    _newWorld = new RelayCommand(
                        p => this.NewWorld(),
                        p => this.ReturnTrue());
                }
                return _newWorld;
            }
        }

        private ICommand _about = null;
        public ICommand AboutCommand
        {
            get
            {
                if (_about == null)
                {
                    _about = new RelayCommand(
                        p => this.About(),
                        p => this.ReturnTrue());
                }
                return _about;
            }
        }

        private ICommand _organismViewer = null;
        public ICommand OrganismViewerCommand
        {
            get
            {
                if (_organismViewer == null)
                {
                    _organismViewer = new RelayCommand(
                        p => this.OrganismViewer(),
                        p => this.ReturnTrue());
                }
                return _organismViewer;
            }
        }
        

        private ICommand _fastForwardSimulator = null;
        public ICommand FastForwardSimulatorCommand
        {
            get
            {
                if (_fastForwardSimulator == null)
                {
                    _fastForwardSimulator = new RelayCommand(
                        p => this.FastForward(),
                        p => this.ReturnTrue());
                }
                return _fastForwardSimulator;
            }
        }

        private ICommand _pausedSimulator = null;
        public ICommand PauseSimulatorCommand
        {
            get
            {
                if (_pausedSimulator == null)
                {
                    _pausedSimulator = new RelayCommand(
                        p => this.PauseResumeRun(),
                        p => this.CanPauseResume());
                }
                return _pausedSimulator;
            }
        }

        public bool CanRun()
        {
            if(State == STATE.RESET || State == STATE.EXTINCT)
            {
                return true;
            }
            return false;
        }

        public bool CanReset()
        {
                return true;
        }

        public bool ReturnTrue()
        {
            return true;
        }

        public bool CanFastForward()
        {
            if (State == STATE.RUNNING || State == STATE.FASTFORWARD)
            {
                return true;
            }
            return false;
        }

        public bool CanPauseResume()
        {
            return true;
        }

        private void FastForward()
        {
            if (State == STATE.RUNNING)
            {
                ShowDisplay = false;
                State = STATE.FASTFORWARD;
                StopTheme();
                FastForwardContent = "Normal speed";
            } 
            else if(State == STATE.FASTFORWARD)
            {
                ShowDisplay = true;
                State = STATE.RUNNING;
                PlayTheme();
                FastForwardContent = "Fast forward";
            }
            EnableDisableBtnsBasedOnState(State);
        }

        private volatile Jump m_jump;
        private long m_jumpSteps;
        private volatile bool m_isJumpStopped;

        /// <summary>
        /// The jump that is under way, or the last one until it is closed, or null
        /// </summary>
        public Jump Jump
        {
            get
            {
                return m_jump;
            }
        }

        /// <summary>
        /// Go many steps ahead as fast as possible, without drawing anything
        /// </summary>
        public void JumpAhead(long steps)
        {
            lock (m_lockStateObject)
            {
                if (SimulationState != STATE.RUNNING && SimulationState != STATE.FASTFORWARD)
                {
                    return;
                }
                m_jump = null;
                m_jumpSteps = steps;
                m_isJumpStopped = false;
                SimulationState = STATE.JUMPING;
            }
            NotifyPropertyChanged(nameof(State));
            ShowDisplay = false;
            FastForwardContent = "Fast forward";
            StopTheme();
            EnableDisableBtnsBasedOnState(STATE.JUMPING);
        }

        /// <summary>
        /// End the jump early, and stay in the world as it is by then
        /// </summary>
        public void StopJump()
        {
            m_isJumpStopped = true;
        }

        /// <summary>
        /// Forget the last jump. One that is still under way carries on.
        /// </summary>
        public void CloseJump()
        {
            if (m_jump?.IsOver == true)
            {
                m_jump = null;
            }
        }

        /// <summary>
        /// The world's own thread calls this after each step of a jump
        /// </summary>
        private void ContinueJump(World.Environment environment)
        {
            Jump jump;
            lock (m_lockStateObject)
            {
                if (SimulationState != STATE.JUMPING) //a new world may have just been asked for
                {
                    return;
                }
                jump = m_jump ??= new Jump(environment, m_jumpSteps);
            }
            if (!jump.HasArrived(environment) && !m_isJumpStopped)
            {
                return;
            }
            jump.Finish(environment);
            lock (m_lockStateObject)
            {
                if (SimulationState != STATE.JUMPING)
                {
                    return;
                }
                SimulationState = STATE.RUNNING;
            }
            NotifyPropertyChanged(nameof(State));
            ShowDisplay = true;
            PlayTheme();
            EnableDisableBtnsBasedOnState(STATE.RUNNING);
        }

        private void Reset()
        {
            PauseContent = "Pause";
            State = STATE.RESET;
            m_jump = null;
            IsExtinct = false;
            EnableDisableBtnsBasedOnState(State);
            StopTheme();
            System.GC.Collect(); //Since reset, good opportunity to force garbage collection
        }

        private void PauseResumeRun()
        {
            if(State == STATE.RUNNING)
            {
                State = STATE.PAUSED;
                PauseContent = "Resume";
                StopTheme();
                System.GC.Collect(); //Since paused, good opportunity to force garbage collection
            } 
            else if(State == STATE.PAUSED)
            {
                PauseContent = "Pause";
                State = STATE.RUNNING;
                PlayTheme();
            }
            EnableDisableBtnsBasedOnState(State);
        }

        /// <summary>
        /// End this world, and begin another once it has stopped
        /// </summary>
        private async void NewWorld()
        {
            ShowDisplay = true;
            FastForwardContent = "Fast forward";
            Reset();
            await m_run;
            StartRun();
        }

        private void StartRun()
        {
            if (!CanRun())
            {
                return;
            }
            PauseContent = "Pause";
            State = STATE.RUNNING;
            PlayTheme();
            m_run = Task.Run(() => Run());
            EnableDisableBtnsBasedOnState(State);
        }

        private void EnableDisableBtnsBasedOnState(STATE theState)
        {
            switch (theState)
            {
                case STATE.EXTINCT:
                    {
                        //just start
                        StartEnabled = true;
                        FastForwardEnabled = PauseEnabled = ResetEnabled = false;
                        break;
                    }
                case STATE.JUMPING:
                    {
                        //just reset. The jump has its own button to stop it
                        ResetEnabled = true;
                        StartEnabled = FastForwardEnabled = PauseEnabled = false;
                        break;
                    }
                case STATE.FASTFORWARD:
                    {
                        //just fastfoward
                        FastForwardEnabled = true;
                        StartEnabled = PauseEnabled = ResetEnabled = false;
                        break;
                    }
                case STATE.PAUSED:
                    {
                        //just puase/resume and reset
                        PauseEnabled = ResetEnabled = true;
                        FastForwardEnabled = StartEnabled = false;
                        break;
                    }
                case STATE.RUNNING:
                    {
                        //everything except start
                        StartEnabled = false;
                        FastForwardEnabled = PauseEnabled = ResetEnabled = true;
                        break;
                    }
                case STATE.RESET:
                    {
                        //just start
                        StartEnabled = true;
                        FastForwardEnabled = PauseEnabled = ResetEnabled = false;
                        break;
                    }
                default:
                    {
                        break;
                    }
            }
        }

        private void About()
        {
            About about = new About();
            about.Show();
        }

        private void OrganismViewer()
        {
            if (State == STATE.EXTINCT)
            {
                State = STATE.RESET;
                IsExtinct = false; //close the message about it
            }
            OrganismViewer organismViewer = new OrganismViewer();
            organismViewer.Show();
        }

        public void Run()
        { 
            try
            {
                World.Environment environment = new World.Environment();
                environment.PopulateDefaultNumbersOfOrganismsAndFoodAtStart();
                SimulationEnvironment = environment;
                DateTime dt;
                DateTime nextUpdate = DateTime.MinValue;
                DateTime nextCensus = DateTime.MinValue;
                SetupStopWatchForFPSCount();

                State = STATE.RUNNING;
                bool ContinueSimulation = true;
                while (ContinueSimulation)
                {
                    bool isPaused;
                    lock (m_lockStateObject)
                    {
                        isPaused = State == STATE.PAUSED;
                        ContinueSimulation = isPaused || State == STATE.RUNNING || State == STATE.FASTFORWARD || State == STATE.JUMPING;
                    }
                    if (isPaused)
                    {
                        Thread.Sleep(15); //Stay in loop, but do no processing (and let the CPU rest)
                        continue;
                    }

                    dt = DateTime.Now;              //Time start of this frame

                    lock (m_lockWorld)
                    {
                        SimulationEnvironment.Step();   //All Organisms perform their next step.
                    }

                    bool hasExtinctionOccured = SimulationEnvironment.OrganismCount == 0;

                    if (State == STATE.JUMPING && !hasExtinctionOccured)
                    {
                        ContinueJump(SimulationEnvironment);
                    }

                    //In fast forward, only tell the window about it now and then, as that takes longer than the step itself
                    if (ShowDisplay || hasExtinctionOccured || dt >= nextUpdate)
                    {
                        nextUpdate = dt.AddMilliseconds(FAST_FORWARD_UPDATE_MILLISECONDS);
                        if (State != STATE.JUMPING || hasExtinctionOccured)
                        {
                            Pictures.Show(SimulationEnvironment);
                        }
                        if (hasExtinctionOccured || dt >= nextCensus)
                        {
                            nextCensus = dt.AddMilliseconds(CENSUS_MILLISECONDS);
                            OrganismCount = SimulationEnvironment.OrganismCount;
                            FoodCount = SimulationEnvironment.FoodCount;
                            LargestOrganismSize = SimulationEnvironment.LargestOrganismSize;
                            HighestGenerationCount = SimulationEnvironment.HighestGenerationCount;
                            StepCount = SimulationEnvironment.CurrentStep;
                            World.Census census = new World.Census(SimulationEnvironment.Organisms);
                            Census = census.ToString();
                            Sizes = census.DescribeSizes() + "\n" + census.DescribeCare();
                            Sight = census.DescribeSight();
                            Plants = census.CountOf(WayOfLife.Plant);
                            Scavengers = census.CountOf(WayOfLife.Scavenger);
                            Grazers = census.CountOf(WayOfLife.Grazer);
                            Hunters = census.CountOf(WayOfLife.Hunter);
                            Ventlings = census.CountOf(WayOfLife.Ventling);
                        }
                    }

                    if (hasExtinctionOccured) //If extinction has occured, set to Extinct
                    {
                        SetExtinct();
                    }
                    else
                    {
                        IsExtinct = false;
                    }

                    //If showing display, must limit to no more than 60 frames per second - e.g. throttle
                    if(ShowDisplay)
                    {
                        LimitSixtyFPS(dt);
                    }

                    RunningFPSCounter++; //Increment FPS value
                }
                ResetOrExtinctionHasOccured();
            }
            catch(Exception ex)
            {
                Debug.WriteLine(ex.Message, ex.StackTrace);
            }
        }

        /// <summary>
        /// The tree of life as it is now, or null if there has been no life yet. This waits for the world to finish a step.
        /// </summary>
        public TreeView LookAtTree(int atLeast, bool isLivingOnly)
        {
            lock (m_lockWorld)
            {
                World.Environment environment = SimulationEnvironment;
                return environment == null ? null : new TreeView(environment.Tree, environment.Tree.Look(atLeast, isLivingOnly, environment.Organisms), environment.CurrentStep);
            }
        }

        private void SetupStopWatchForFPSCount()
        {
            m_stopWatch = new ClockTimer.Timer
            {
                Interval = 1000
            };
            m_stopWatch.Elapsed += CalculateFPSTimedEvent; // Hook up the Elapsed event for the timer; after time interval, call OnTimedEvent                 
            m_stopWatch.Enabled = true; // Start the timer
        }

        /// <summary>
        /// When an extinction or stopped 'reset' event has occured; then tidy up in order to allow for a new 'start' event to occur. 
        /// </summary>
        private void ResetOrExtinctionHasOccured()
        {
            Pictures.Clear();
            m_stopWatch.Stop();
            FramesPerSecond = "0";
        }

        /// <summary>
        /// Limit to 60FPS if framerate is higher.
        /// </summary>
        /// <param name="dt">Is subtracted from Now time to dtermine how fast a frame occured </param>
        private void LimitSixtyFPS(DateTime dt)
        {
            double timeRunning = DateTime.Now.Subtract(dt).TotalMilliseconds;
            if (timeRunning < 15) //should be 16.6666
            {
                Thread.Sleep(15 - (int)timeRunning);
            }
        }

        private void SetExtinct()
        {
            State = STATE.EXTINCT;
            m_jump = null; //there is nothing left to compare
            ShowDisplay = true;
            FastForwardContent = "Fast forward";
            IsExtinct = true;
            EnableDisableBtnsBasedOnState(State);
        }

        private bool m_isExtinct = false;
        public bool IsExtinct
        {
            get
            {
                return m_isExtinct;
            }
            set
            {
                if(m_isExtinct != value)
                {
                    m_isExtinct = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private void CalculateFPSTimedEvent(Object source, System.Timers.ElapsedEventArgs e)
        {
            FramesPerSecond = Convert.ToString(RunningFPSCounter);
        }

        private long m_stepCount = 0;
        public long StepCount
        {
            get
            {
                return m_stepCount;
            }
            set
            {
                m_stepCount = value;
                NotifyPropertyChanged();
            }
        }

        private int m_ventlings = 0;
        public int Ventlings
        {
            get
            {
                return m_ventlings;
            }
            set
            {
                m_ventlings = value;
                NotifyPropertyChanged();
            }
        }

        private int m_plants = 0;
        public int Plants
        {
            get
            {
                return m_plants;
            }
            set
            {
                m_plants = value;
                NotifyPropertyChanged();
            }
        }

        private int m_scavengers = 0;
        public int Scavengers
        {
            get
            {
                return m_scavengers;
            }
            set
            {
                m_scavengers = value;
                NotifyPropertyChanged();
            }
        }

        private int m_grazers = 0;
        public int Grazers
        {
            get
            {
                return m_grazers;
            }
            set
            {
                m_grazers = value;
                NotifyPropertyChanged();
            }
        }

        private int m_hunters = 0;
        public int Hunters
        {
            get
            {
                return m_hunters;
            }
            set
            {
                m_hunters = value;
                NotifyPropertyChanged();
            }
        }

        private int m_organismCount = 0;
        public int OrganismCount
        {
            get
            {
                return m_organismCount; 
            }
            set
            {
                m_organismCount = value;
                NotifyPropertyChanged();
            }
        }

        private string m_sight = "";
        public string Sight
        {
            get
            {
                return m_sight;
            }
            set
            {
                m_sight = value;
                NotifyPropertyChanged();
            }
        }

        private string m_sizes = "";
        public string Sizes
        {
            get
            {
                return m_sizes;
            }
            set
            {
                m_sizes = value;
                NotifyPropertyChanged();
            }
        }

        private string m_census = "";
        public string Census
        {
            get
            {
                return m_census;
            }
            set
            {
                m_census = value;
                NotifyPropertyChanged();
            }
        }

        private int m_foodCount = 0;
        public int FoodCount
        {
            get
            {
                return m_foodCount;
            }
            set
            {
                m_foodCount = value;
                NotifyPropertyChanged();
            }
        }

        private int m_foodRate;
        public int FoodRate
        {
            get
            {
                return m_foodRate;
            }
            set
            {
                if (m_foodRate != value)
                {
                    m_foodRate = World.Environment.FoodRate = value;
                }
            }
        }


        private volatile int m_defaultFoodAmtAtStart;
        public int DefaultFoodAmtAtStart
        {
            get
            {
                return m_defaultFoodAmtAtStart;
            }
            set
            {
                if(m_defaultFoodAmtAtStart != value)
                {
                    m_defaultFoodAmtAtStart = World.Environment.DefaultFoodAmtAtStart = value;
                }
            }
        }
        private volatile int s_defaultOrganismAmtAtStart;
        public int DefaultOrganismAmtAtStart
        {
            get
            {
                return s_defaultOrganismAmtAtStart;
            }
            set
            {
                if (s_defaultOrganismAmtAtStart != value)
                {
                    s_defaultOrganismAmtAtStart = World.Environment.DefaultOrganismAmtAtStart = value;
                }
            }
        }
        

        private static int m_foodExpiryTime;
        public int FoodExpiryTime
        {
            get
            {
                return m_foodExpiryTime;
            }
            set
            {
                if (m_foodExpiryTime != value)
                {
                    m_foodExpiryTime = World.Environment.FoodExpiryTime = value;
                }
            }
        }

        private volatile int m_fps = 0;
        public string FramesPerSecond
        {
            get
            {
               return $"{m_fps:N0} steps a second";
            }
            set
            {
                m_fps = Convert.ToInt32(value);
                if (ShowDisplay && m_fps > 60)
                {
                    m_fps = 60;
                }
                RunningFPSCounter = 0;
                NotifyPropertyChanged();
            }
        }

        private volatile int m_largestOrganismSize = 0;
        public int LargestOrganismSize
        {
            get
            {
                return m_largestOrganismSize;
            }
            set
            {
                m_largestOrganismSize = SimulationEnvironment.LargestOrganismSize;
                NotifyPropertyChanged();
            }
        }
        private volatile int m_highestGenerationCount = 0;
        public int HighestGenerationCount
        {
            get
            {
                return m_highestGenerationCount;
            }
            set
            {
                m_highestGenerationCount = SimulationEnvironment.HighestGenerationCount;
                NotifyPropertyChanged();
            }
        }

        private static volatile bool s_showDisplay = true;
        public static bool ShowDisplay
        {
            get
            {
                return s_showDisplay;
            }
            set
            {
                s_showDisplay = value;
            }
        }

        private static volatile bool s_allowMutation = true;
        public static bool AllowMutation
        {
            get
            {
                return s_allowMutation;
            }
            set
            {
                s_allowMutation = World.Environment.AllowMutation = value;
            }
        }

        private static volatile bool m_sound = true;
        public bool Sound
        {
            get
            {
                return m_sound;
            }
            set
            {
                if(m_sound != value)
                {
                    m_sound = value;
                    if (m_sound && State == STATE.RUNNING)
                    {
                        PlayTheme();
                    }
                    else
                    {
                        StopTheme();
                    }
                    NotifyPropertyChanged();
                }
            }
        }

        public void PlayTheme()
        {
            if(Sound)
            {
                Task.Run(() =>
                {
                    SoundManager.PlayTheme();
                });
            }
        }

        private void StopTheme()
        {
            Task.Run(() =>
            {
                SoundManager.StopTheme();
            });
        }

        private volatile STATE SimulationState = STATE.RESET;
        public STATE State
        {
            get
            {
                lock (m_lockStateObject)
                {
                    return SimulationState;
                }
            }
            set
            {
                lock (m_lockStateObject)
                {
                    SimulationState = value;
                }
                NotifyPropertyChanged();
            }
        }

        private string m_pauseContent = "Pause";
        public string PauseContent
        {
            get
            {
                return m_pauseContent;
            }
            set
            {
                m_pauseContent = value;
                NotifyPropertyChanged();
            }
        }

        private string m_fastForwardContent = "Fast forward";
        public string FastForwardContent
        {
            get
            {
                return m_fastForwardContent;
            }
            set
            {
                m_fastForwardContent = value;
                NotifyPropertyChanged();
            }
        }
        
        public bool HasRock
        {
            get
            {
                return World.Environment.HasRock;
            }
            set
            {
                World.Environment.HasRock = value; //for the next world
            }
        }

        public bool HasVents
        {
            get
            {
                return World.Environment.HasVents;
            }
            set
            {
                World.Environment.HasVents = value; //for the next world
            }
        }

        public double WorldHeight
        {
            get
            {
                return World.Environment.WorldHeight - PetriDishBorderThickness * 2;
            }
            set
            {
                World.Environment.WorldHeight = Convert.ToInt32(value); //for the next world
            }
        }

        public double WorldWidth
        {
            get
            {
                return World.Environment.WorldWidth - PetriDishBorderThickness * 2; 
            }
            set
            {
                World.Environment.WorldWidth = Convert.ToInt32(value); //for the next world
            }
        }

        private bool m_startEnabled = true;
        public bool StartEnabled
        {
            get
            {
                return m_startEnabled;
            }
            set
            {
                if(m_startEnabled != value)
                {
                    m_startEnabled = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private bool m_pauseEnabled = false;
        public bool PauseEnabled
        {
            get
            {
                return m_pauseEnabled;
            }
            set
            {
                if(m_pauseEnabled != value)
                {
                    m_pauseEnabled = value;
                    NotifyPropertyChanged();
                }
            }
        }

        /// <summary>
        /// Whether a jump could begin now
        /// </summary>
        public bool JumpEnabled
        {
            get
            {
                return State == STATE.RUNNING || State == STATE.FASTFORWARD;
            }
        }

        private bool m_fastForwardEnabled = false;
        public bool FastForwardEnabled
        {
            get
            {
                return m_fastForwardEnabled;
            }
            set
            {
                if(m_fastForwardEnabled != value)
                {
                    m_fastForwardEnabled = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private bool m_resetEnabled = false;
        public bool ResetEnabled
        {
            get
            {
                return m_resetEnabled;
            }
            set
            {
                if(m_resetEnabled != value)
                {
                    m_resetEnabled = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private void NotifyPropertyChanged([CallerMemberName] String propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}