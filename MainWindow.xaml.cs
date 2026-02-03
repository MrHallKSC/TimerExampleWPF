using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace TimerExampleWPF
{
    /// <summary>
    /// AQA 7517 exemplar: using a timer to trigger an action once per second in a WPF app.
    ///
    /// ─────────────────────────────────────────────────────────────────────────────
    /// What is a timer object?
    /// ─────────────────────────────────────────────────────────────────────────────
    /// A timer is an object that measures time and repeatedly signals your program
    /// when a time interval has passed.
    ///
    /// In event-driven programming (like WPF), a timer is commonly used to:
    /// - Run code at regular intervals (e.g., every 1 second)
    /// - Update a user interface without freezing it
    /// - Animate/move objects
    /// - Perform periodic checks (polling) such as checking a file, sensor, or network state
    ///
    /// Instead of writing a loop like "while(true) { wait; do something }",
    /// which can block the program, a timer raises an event (Tick) periodically.
    /// Your code responds to that event when it happens.
    ///
    /// ─────────────────────────────────────────────────────────────────────────────
    /// Why DispatcherTimer in WPF?
    /// ─────────────────────────────────────────────────────────────────────────────
    /// WPF has a "UI thread" that is responsible for:
    /// - drawing the window
    /// - handling mouse/keyboard input
    /// - updating controls like TextBox / Canvas / Button
    ///
    /// WPF controls must be updated on the UI thread.
    /// DispatcherTimer is designed for WPF because:
    /// - its Tick event runs on the UI thread
    /// - meaning we can safely update the TextBox and move shapes on the Canvas
    ///
    /// (Other timer types exist in .NET, but some run on background threads and require
    /// extra work to safely update the UI.)
    ///
    /// ─────────────────────────────────────────────────────────────────────────────
    /// How the "Tick" event works
    /// ─────────────────────────────────────────────────────────────────────────────
    /// 1) We create a DispatcherTimer object.
    /// 2) We set its Interval to 1 second.
    /// 3) We attach (subscribe) a method to its Tick event.
    /// 4) When we call Start(), the timer begins counting time.
    /// 5) Every time 1 second passes, the timer raises the Tick event.
    /// 6) Our method runs, allowing us to update program state and UI.
    /// 7) Stop() pauses the ticks.
    ///
    /// The important idea: the timer does not "pause the program".
    /// The program continues to respond to user input, and the timer event is handled
    /// whenever the UI thread is able to process it.
    ///
    /// ─────────────────────────────────────────────────────────────────────────────
    /// Accuracy and limitations (useful for evaluation/discussion)
    /// ─────────────────────────────────────────────────────────────────────────────
    /// - Interval means "aim for this frequency", not a perfect scientific guarantee.
    /// - If the UI thread is busy (e.g., heavy calculations), ticks can be delayed.
    /// - If the Tick handler takes too long, the UI can appear to freeze and timing drifts.
    ///
    /// Good practice: keep Tick handlers short and fast.
    ///
    /// ─────────────────────────────────────────────────────────────────────────────
    /// Why might you use a timer in an NEA project?
    /// ─────────────────────────────────────────────────────────────────────────────
    /// A timer is often a strong design choice when the problem involves time-based behavior.
    /// Example NEA features that commonly need a timer:
    /// - A countdown clock (quiz app, revision app, game, escape-room style task)
    /// - Periodically refreshing data (weather display, network monitor, dashboard)
    /// - Simulating a process that changes every second (traffic lights, queue simulation)
    /// - Moving/animating objects (simple games, visualizations)
    /// - Spawning new items at fixed intervals (e.g., enemies or targets)
    ///
    /// In analysis/design terms:
    /// - It supports "automatic updates at regular intervals"
    /// - It demonstrates event-driven programming and state changes over time
    /// </summary>
    public partial class MainWindow : Window
    {
        // The timer object responsible for generating a Tick event repeatedly.
        private readonly DispatcherTimer _timer;

        // A simple state variable: how many seconds have passed since reset.
        private int _secondsElapsed;

        // Random number generator used to pick a new location for the dot on each tick.
        private readonly Random _random = new();

        // The dot displayed on the screen. We create it once and then move it around.
        private readonly Ellipse _dot;

        // Dot size in pixels (width and height).
        private const double DotSize = 10;

        public MainWindow()
        {
            InitializeComponent();

            // Create the timer.
            // The timer exists even when stopped; Start() and Stop() control whether it ticks.
            _timer = new DispatcherTimer
            {
                // Set the timer interval to one second.
                // That means the Tick event is raised about once every 1000 milliseconds.
                Interval = TimeSpan.FromSeconds(1)
            };

            // Subscribe our method to the Tick event.
            // After this line, every time the timer ticks, Timer_Tick(...) will run.
            _timer.Tick += Timer_Tick;

            // Create the dot (a simple circle) that we will move around the canvas.
            _dot = new Ellipse
            {
                Width = DotSize,
                Height = DotSize,
                Fill = Brushes.DodgerBlue,
                Stroke = Brushes.MidnightBlue,
                StrokeThickness = 1
            };

            // Add the dot to the canvas so it becomes visible.
            DotCanvas.Children.Add(_dot);

            // Update the textbox immediately so the user sees a value on startup.
            UpdateOutput();

            // We do NOT position the dot here using ActualWidth/ActualHeight because:
            // - during the constructor, WPF has not finished layout yet
            // - the canvas may report ActualWidth/ActualHeight as 0
            //
            // Instead, we position it once the window has fully loaded (see MainWindow_Loaded).
        }

        /// <summary>
        /// Runs once after the window loads.
        ///
        /// "Loaded" is a WPF event fired when:
        /// - the Window has been created
        /// - the controls are ready
        /// - WPF has completed layout (measure + arrange)
        ///
        /// This is important for this project because we rely on:
        /// - DotCanvas.ActualWidth
        /// - DotCanvas.ActualHeight
        ///
        /// These represent the REAL on-screen size of the canvas.
        /// Using Loaded ensures those values are correct before we calculate random positions.
        /// </summary>
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            MoveDotToRandomLocation();
        }

        /// <summary>
        /// This method is called each time the timer ticks (once per second while running).
        ///
        /// The Tick event is the timer "signal" to tell us the interval has passed.
        /// Each tick we:
        /// - update our program state (increment seconds)
        /// - update the dot's position (visual change)
        /// - update the textbox (display change)
        /// </summary>
        private void Timer_Tick(object? sender, EventArgs e)
        {
            _secondsElapsed++;
            MoveDotToRandomLocation();
            UpdateOutput();
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            // Start the timer ticking once per second.
            _timer.Start();
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            // Stop the timer. No further Tick events will be raised until Start() is called again.
            _timer.Stop();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            // Reset the state variable. (This does not automatically start/stop the timer.)
            _secondsElapsed = 0;
            UpdateOutput();
        }

        /// <summary>
        /// Updates the textbox so it matches the current value of _secondsElapsed.
        ///
        /// Separating it into a method keeps Tick and button code simpler and clearer.
        /// </summary>
        private void UpdateOutput()
        {
            OutputTextBox.Text = $"Seconds elapsed: {_secondsElapsed}";
        }

        /// <summary>
        /// Moves the dot to a random location within the canvas.
        ///
        /// How positioning works on a Canvas:
        /// - Canvas.SetLeft(element, x) sets the element's X coordinate from the left edge.
        /// - Canvas.SetTop(element, y) sets the element's Y coordinate from the top edge.
        ///
        /// We subtract DotSize to ensure the dot stays fully visible (not clipped at the edges).
        /// </summary>
        private void MoveDotToRandomLocation()
        {
            // ActualWidth/ActualHeight are the rendered (real) size values after layout.
            double canvasWidth = DotCanvas.ActualWidth;
            double canvasHeight = DotCanvas.ActualHeight;

            // If the canvas is too small (or not measured yet), do nothing safely.
            if (canvasWidth <= DotSize || canvasHeight <= DotSize)
                return;

            // Maximum X/Y positions that still keep the dot fully inside the canvas.
            double maxX = canvasWidth - DotSize;
            double maxY = canvasHeight - DotSize;

            // NextDouble() gives a random number in the range [0, 1).
            // Multiply by maxX/maxY to scale into the canvas coordinate range.
            double x = _random.NextDouble() * maxX;
            double y = _random.NextDouble() * maxY;

            // Apply the new position.
            System.Windows.Controls.Canvas.SetLeft(_dot, x);
            System.Windows.Controls.Canvas.SetTop(_dot, y);
        }
    }
}