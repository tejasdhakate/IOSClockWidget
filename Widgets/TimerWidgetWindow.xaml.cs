using System;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace IOSClockWidget.Widgets
{
    public partial class TimerWidgetWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly Action _onCustomize;
        private readonly Action _onHide;
        private readonly DispatcherTimer _timer;
        private bool _isRunning;
        private bool _isBreakMode;
        private int _totalSeconds;
        private int _remainingSeconds;
        private bool _isInitializing = true;
        private const double BarTrackWidth = 180;

        public TimerWidgetWindow(AppSettings settings, Action onCustomize, Action onHide)
        {
            InitializeComponent();
            _settings = settings;
            _onCustomize = onCustomize;
            _onHide = onHide;

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += Timer_Tick;
            LocationChanged += Window_LocationChanged;

            ResetTimer(false);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ApplySettings();
            Win32GlassHelper.RestorePosition(this, _settings.TimerX, _settings.TimerY, 32, 490);
            _isInitializing = false;
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            base.OnClosed(e);
        }

        public void ApplySettings()
        {
            Win32GlassHelper.ApplyCardStyle(this, CardBorder, _settings);
            Brush accent = Win32GlassHelper.GetAccentBrush(_settings);
            ModeText.Foreground = accent;
            ProgressBarFill.Background = accent;

            if (!_isRunning)
            {
                ResetTimer(_isBreakMode);
            }
            UpdateModeButtons();
        }

        public void ResetPosition()
        {
            Win32GlassHelper.RestorePosition(this, -1, -1, 32, 490);
            _settings.TimerX = Left;
            _settings.TimerY = Top;
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (_remainingSeconds > 0)
            {
                _remainingSeconds--;
                UpdateDisplay();
            }
            else
            {
                _timer.Stop();
                _isRunning = false;
                StartPauseBtn.Content = "Start";
                try { SystemSounds.Exclamation.Play(); } catch { }
                ResetTimer(!_isBreakMode);
            }
        }

        private void ResetTimer(bool breakMode)
        {
            _isBreakMode = breakMode;
            int minutes = _isBreakMode ? Math.Max(1, _settings.TimerBreakMinutes) : Math.Max(1, _settings.TimerWorkMinutes);
            _totalSeconds = minutes * 60;
            _remainingSeconds = _totalSeconds;
            ModeText.Text = _isBreakMode ? "BREAK TIMER" : "FOCUS TIMER";
            UpdateModeButtons();
            UpdateDisplay();
        }

        private void UpdateModeButtons()
        {
            var active = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255));
            var inactive = new SolidColorBrush(Color.FromArgb(34, 255, 255, 255));
            FocusModeBtn.Background = !_isBreakMode ? active : inactive;
            BreakModeBtn.Background = _isBreakMode ? active : inactive;
        }

        private void UpdateDisplay()
        {
            var ts = TimeSpan.FromSeconds(_remainingSeconds);
            TimeDisplay.Text = ts.TotalHours >= 1
                ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                : $"{ts.Minutes:D2}:{ts.Seconds:D2}";

            double ratio = _totalSeconds > 0 ? (double)_remainingSeconds / _totalSeconds : 0;
            ProgressBarFill.Width = Math.Max(0, BarTrackWidth * ratio);
        }

        private void StartPause_Click(object sender, RoutedEventArgs e)
        {
            if (_isRunning)
            {
                _timer.Stop();
                _isRunning = false;
                StartPauseBtn.Content = "Start";
            }
            else
            {
                _timer.Start();
                _isRunning = true;
                StartPauseBtn.Content = "Pause";
            }
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            _isRunning = false;
            StartPauseBtn.Content = "Start";
            ResetTimer(_isBreakMode);
        }

        private void FocusMode_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            _isRunning = false;
            StartPauseBtn.Content = "Start";
            ResetTimer(false);
        }

        private void BreakMode_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            _isRunning = false;
            StartPauseBtn.Content = "Start";
            ResetTimer(true);
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.OriginalSource is not Button)
            {
                try { DragMove(); } catch { }
            }
        }

        private void Window_LocationChanged(object? sender, EventArgs e)
        {
            if (_isInitializing) return;
            _settings.TimerX = Left;
            _settings.TimerY = Top;
            _settings.Save();
        }

        private void Customize_Click(object sender, RoutedEventArgs e) => _onCustomize();
        private void Hide_Click(object sender, RoutedEventArgs e) => _onHide();
    }
}
