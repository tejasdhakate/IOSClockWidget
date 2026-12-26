using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace IOSClockWidget.Widgets
{
    public partial class SystemMonitorWidgetWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly Action _onCustomize;
        private readonly Action _onHide;
        private readonly DispatcherTimer _timer;
        private bool _isInitializing = true;
        private const double BarTrackWidth = 200;

        public SystemMonitorWidgetWindow(AppSettings settings, Action onCustomize, Action onHide)
        {
            InitializeComponent();
            _settings = settings;
            _onCustomize = onCustomize;
            _onHide = onHide;

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            _timer.Tick += (s, e) => RefreshStats();
            LocationChanged += Window_LocationChanged;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ApplySettings();
            Win32GlassHelper.RestorePosition(this, _settings.SystemX, _settings.SystemY, 32, 296);
            RefreshStats();
            _timer.Start();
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
            TitleText.Foreground = Win32GlassHelper.GetAccentBrush(_settings);
            CpuPanel.Visibility = _settings.ShowCpuBar ? Visibility.Visible : Visibility.Collapsed;
            RamPanel.Visibility = _settings.ShowRamBar ? Visibility.Visible : Visibility.Collapsed;
            BatteryPanel.Visibility = _settings.ShowBatteryBar ? Visibility.Visible : Visibility.Collapsed;

            int visibleCount = (_settings.ShowCpuBar ? 1 : 0)
                             + (_settings.ShowRamBar ? 1 : 0)
                             + (_settings.ShowBatteryBar ? 1 : 0);
            Height = visibleCount switch
            {
                0 => 64,
                1 => 104,
                2 => 140,
                _ => 178
            };
        }

        public void ResetPosition()
        {
            Win32GlassHelper.RestorePosition(this, -1, -1, 32, 296);
            _settings.SystemX = Left;
            _settings.SystemY = Top;
        }

        private void RefreshStats()
        {
            double cpu = Win32GlassHelper.GetCpuUsagePercent();
            CpuValue.Text = $"{cpu:0}%";
            CpuBar.Width = Math.Max(4, BarTrackWidth * (cpu / 100.0));

            var (ramPct, usedGb, totalGb) = Win32GlassHelper.GetMemoryUsage();
            RamValue.Text = totalGb > 0 ? $"{ramPct:0}% ({usedGb:0.0}/{totalGb:0} GB)" : $"{ramPct:0}%";
            RamBar.Width = Math.Max(4, BarTrackWidth * (ramPct / 100.0));

            var (batPct, isCharging, hasBattery) = Win32GlassHelper.GetBatteryStatus();
            if (hasBattery)
            {
                BatteryLabel.Text = isCharging ? "BATTERY ⚡" : "BATTERY";
                BatteryValue.Text = $"{batPct}%";
                BatteryBar.Width = Math.Max(4, BarTrackWidth * (batPct / 100.0));
                BatteryBar.Background = batPct <= 20 && !isCharging
                    ? new SolidColorBrush(Color.FromRgb(0xFF, 0x45, 0x3A))
                    : new SolidColorBrush(Color.FromRgb(0x4C, 0xD9, 0x64));
            }
            else
            {
                BatteryLabel.Text = "POWER";
                BatteryValue.Text = "AC Power";
                BatteryBar.Width = BarTrackWidth;
                BatteryBar.Background = new SolidColorBrush(Color.FromRgb(0x4C, 0xD9, 0x64));
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void Window_LocationChanged(object? sender, EventArgs e)
        {
            if (_isInitializing) return;
            _settings.SystemX = Left;
            _settings.SystemY = Top;
            _settings.Save();
        }

        private void Customize_Click(object sender, RoutedEventArgs e) => _onCustomize();
        private void Hide_Click(object sender, RoutedEventArgs e) => _onHide();
    }
}
