using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using IOSClockWidget.Widgets;

namespace IOSClockWidget
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private readonly AppSettings _settings;
        private bool _isCustomizing = false;
        private bool _isInitializing = true;

        private CalendarWidgetWindow? _calendarWindow;
        private SystemMonitorWidgetWindow? _systemWindow;
        private WeatherWidgetWindow? _weatherWindow;
        private WorldClockWidgetWindow? _worldClockWindow;
        private NotesWidgetWindow? _notesWindow;
        private TimerWidgetWindow? _timerWindow;

        public MainWindow()
        {
            InitializeComponent();
            _settings = AppSettings.Load();

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();

            LocationChanged += Window_LocationChanged;
            MouseEnter += MainWindow_MouseEnter;
            MouseLeave += MainWindow_MouseLeave;
        }

        private void Window_Loaded(object? sender, RoutedEventArgs e)
        {
            ApplySettings();
            SyncWidgetWindows();

            if (_settings.WindowX >= 0 && _settings.WindowY >= 0 &&
                _settings.WindowX < SystemParameters.VirtualScreenWidth &&
                _settings.WindowY < SystemParameters.VirtualScreenHeight)
            {
                Left = _settings.WindowX;
                Top = _settings.WindowY;
            }

            Win32GlassHelper.SetAcrylicBlur(this, _settings.AcrylicBlurEnabled && _settings.BackgroundOpacity > 0.05);
            _isInitializing = false;
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            CloseAllChildWidgets();
            base.OnClosed(e);
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            UpdateClock();
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            DateText.Text = now.ToString("dddd, MMMM d").ToUpper();

            string format = _settings.Is24HourFormat ? "HH:mm" : "h:mm";
            ClockText.Text = now.ToString(format);

            if (_settings.ShowSeconds)
            {
                SecondsText.Text = now.ToString("ss");
                SecondsText.Visibility = Visibility.Visible;
            }
            else
            {
                SecondsText.Visibility = Visibility.Collapsed;
            }
        }

        private void ApplySettings()
        {
            // 1. Font
            var font = new FontFamily(_settings.FontFamilyName);
            ClockText.FontFamily = font;
            SecondsText.FontFamily = font;
            DateText.FontFamily = new FontFamily("Segoe UI Semibold, SF Pro Text, Arial, sans-serif");

            // 2. Color
            try
            {
                if (_settings.FontColorHex.Equals("WelcomeGradient", StringComparison.OrdinalIgnoreCase))
                {
                    var gradient = new LinearGradientBrush
                    {
                        StartPoint = new Point(0, 0),
                        EndPoint = new Point(1, 0)
                    };
                    gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#F3E9C4"), 0.0));
                    gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#75D2FA"), 0.55));
                    gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#007AFF"), 1.0));
                    ClockText.Foreground = gradient;

                    DateText.Foreground = new SolidColorBrush(Color.FromArgb(235, 117, 210, 250));

                    var secondsGradient = new LinearGradientBrush
                    {
                        StartPoint = new Point(0, 0),
                        EndPoint = new Point(1, 0)
                    };
                    secondsGradient.GradientStops.Add(new GradientStop(Color.FromArgb(170, 0xF3, 0xE9, 0xC4), 0.0));
                    secondsGradient.GradientStops.Add(new GradientStop(Color.FromArgb(170, 0x75, 0xD2, 0xFA), 0.55));
                    secondsGradient.GradientStops.Add(new GradientStop(Color.FromArgb(170, 0x00, 0x7A, 0xFF), 1.0));
                    SecondsText.Foreground = secondsGradient;
                }
                else if (_settings.FontColorHex.Equals("ClearGlass", StringComparison.OrdinalIgnoreCase))
                {
                    ClockText.Foreground = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255));
                    DateText.Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255));
                    SecondsText.Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255));
                }
                else
                {
                    var color = (Color)ColorConverter.ConvertFromString(_settings.FontColorHex);
                    var brush = new SolidColorBrush(color);
                    ClockText.Foreground = brush;
                    DateText.Foreground = new SolidColorBrush(Color.FromArgb((byte)(color.A * 0.85), color.R, color.G, color.B));
                    SecondsText.Foreground = new SolidColorBrush(Color.FromArgb((byte)(color.A * 0.7), color.R, color.G, color.B));
                }
            }
            catch
            {
                ClockText.Foreground = Brushes.White;
                DateText.Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255));
                SecondsText.Foreground = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));
            }

            // 3. UI controls sync
            bool prevInit = _isInitializing;
            _isInitializing = true;

            FormatCheckbox.IsChecked = _settings.Is24HourFormat;
            SecondsCheckbox.IsChecked = _settings.ShowSeconds;
            TopmostCheckbox.IsChecked = _settings.IsTopmost;
            Topmost = _settings.IsTopmost;

            CalendarToggle.IsChecked = _settings.ShowCalendar;
            SystemToggle.IsChecked = _settings.ShowSystemMonitor;
            WeatherToggle.IsChecked = _settings.ShowWeather;
            WorldClockToggle.IsChecked = _settings.ShowWorldClock;
            NotesToggle.IsChecked = _settings.ShowNotes;
            TimerToggle.IsChecked = _settings.ShowTimer;

            CalendarMondayCheckbox.IsChecked = _settings.CalendarStartMonday;
            CpuBarCheckbox.IsChecked = _settings.ShowCpuBar;
            RamBarCheckbox.IsChecked = _settings.ShowRamBar;
            BatteryBarCheckbox.IsChecked = _settings.ShowBatteryBar;

            WeatherCityInput.Text = _settings.WeatherCity;
            WeatherCelsiusCheckbox.IsChecked = _settings.WeatherUseCelsius;
            TimerWorkInput.Text = _settings.TimerWorkMinutes.ToString();
            TimerBreakInput.Text = _settings.TimerBreakMinutes.ToString();

            var activeIds = new HashSet<string>(_settings.WorldClockZones.Select(z => z.TimeZoneId), StringComparer.OrdinalIgnoreCase);
            TzNewYork.IsChecked = activeIds.Contains("Eastern Standard Time");
            TzLondon.IsChecked = activeIds.Contains("GMT Standard Time");
            TzTokyo.IsChecked = activeIds.Contains("Tokyo Standard Time");
            TzDubai.IsChecked = activeIds.Contains("Arabian Standard Time");
            TzSingapore.IsChecked = activeIds.Contains("Singapore Standard Time");
            TzSydney.IsChecked = activeIds.Contains("AUS Eastern Standard Time");
            TzSF.IsChecked = activeIds.Contains("Pacific Standard Time");

            if (_settings.FontColorHex.Equals("WelcomeGradient", StringComparison.OrdinalIgnoreCase))
                HexInput.Text = "GRADIENT";
            else if (_settings.FontColorHex.Equals("ClearGlass", StringComparison.OrdinalIgnoreCase))
                HexInput.Text = "GLASS";
            else
                HexInput.Text = _settings.FontColorHex.TrimStart('#');

            OpacitySlider.Value = _settings.BackgroundOpacity;
            OpacityValueText.Text = $"{(int)(_settings.BackgroundOpacity * 100)}%";

            FontSizeSlider.Value = _settings.FontSize;
            FontSizeValueText.Text = $"{(int)_settings.FontSize}pt";
            ClockText.FontSize = _settings.FontSize;

            var activeBg = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255));
            var inactiveBg = new SolidColorBrush(Color.FromArgb(34, 255, 255, 255));
            BackdropClearBtn.Background = _settings.BackdropStyle == "Clear" ? activeBg : inactiveBg;
            BackdropTranslucentBtn.Background = _settings.BackdropStyle == "Translucent" ? activeBg : inactiveBg;
            BackdropAcrylicBtn.Background = _settings.BackdropStyle == "Acrylic" ? activeBg : inactiveBg;

            _isInitializing = prevInit;

            // 4. Card Background & Opacity
            Win32GlassHelper.ApplyCardStyle(this, MainBorder, _settings);

            if (TextShadow != null)
            {
                if (_settings.BackgroundOpacity <= 0.05)
                {
                    TextShadow.Opacity = 0.7;
                    TextShadow.BlurRadius = 12;
                }
                else
                {
                    TextShadow.Opacity = 0.3;
                    TextShadow.BlurRadius = 6;
                }
            }

            UpdateClock();
            ApplySettingsToChildWidgets();
        }

        private void SyncWidgetWindows()
        {
            SyncWindow(ref _calendarWindow, _settings.ShowCalendar,
                () => new CalendarWidgetWindow(_settings, () => ToggleCustomize(true), () => { _settings.ShowCalendar = false; _settings.Save(); ApplySettings(); SyncWidgetWindows(); }));

            SyncWindow(ref _systemWindow, _settings.ShowSystemMonitor,
                () => new SystemMonitorWidgetWindow(_settings, () => ToggleCustomize(true), () => { _settings.ShowSystemMonitor = false; _settings.Save(); ApplySettings(); SyncWidgetWindows(); }));

            SyncWindow(ref _weatherWindow, _settings.ShowWeather,
                () => new WeatherWidgetWindow(_settings, () => ToggleCustomize(true), () => { _settings.ShowWeather = false; _settings.Save(); ApplySettings(); SyncWidgetWindows(); }));

            SyncWindow(ref _worldClockWindow, _settings.ShowWorldClock,
                () => new WorldClockWidgetWindow(_settings, () => ToggleCustomize(true), () => { _settings.ShowWorldClock = false; _settings.Save(); ApplySettings(); SyncWidgetWindows(); }));

            SyncWindow(ref _notesWindow, _settings.ShowNotes,
                () => new NotesWidgetWindow(_settings, () => ToggleCustomize(true), () => { _settings.ShowNotes = false; _settings.Save(); ApplySettings(); SyncWidgetWindows(); }));

            SyncWindow(ref _timerWindow, _settings.ShowTimer,
                () => new TimerWidgetWindow(_settings, () => ToggleCustomize(true), () => { _settings.ShowTimer = false; _settings.Save(); ApplySettings(); SyncWidgetWindows(); }));
        }

        private static void SyncWindow<T>(ref T? instance, bool shouldShow, Func<T> factory) where T : Window
        {
            if (shouldShow)
            {
                if (instance == null)
                {
                    instance = factory();
                    instance.Show();
                }
            }
            else if (instance != null)
            {
                instance.Close();
                instance = null;
            }
        }

        private void ApplySettingsToChildWidgets()
        {
            _calendarWindow?.ApplySettings();
            _systemWindow?.ApplySettings();
            _weatherWindow?.ApplySettings();
            _worldClockWindow?.ApplySettings();
            _notesWindow?.ApplySettings();
            _timerWindow?.ApplySettings();
        }

        private void CloseAllChildWidgets()
        {
            _calendarWindow?.Close(); _calendarWindow = null;
            _systemWindow?.Close(); _systemWindow = null;
            _weatherWindow?.Close(); _weatherWindow = null;
            _worldClockWindow?.Close(); _worldClockWindow = null;
            _notesWindow?.Close(); _notesWindow = null;
            _timerWindow?.Close(); _timerWindow = null;
        }

        // Window dragging
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && !_isCustomizing)
            {
                try { DragMove(); } catch { }
            }
        }

        private void ClockFaceArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleCustomize(!_isCustomizing);
            }
        }

        private void Window_LocationChanged(object? sender, EventArgs e)
        {
            if (!_isInitializing && !_isCustomizing)
            {
                _settings.WindowX = Left;
                _settings.WindowY = Top;
                _settings.Save();
            }
        }

        private void MainWindow_MouseEnter(object sender, MouseEventArgs e)
        {
            if (!_isCustomizing)
            {
                EditHint.Visibility = Visibility.Visible;
                var anim = new DoubleAnimation(0.7, TimeSpan.FromSeconds(0.2));
                EditHint.BeginAnimation(TextBlock.OpacityProperty, anim);
            }
        }

        private void MainWindow_MouseLeave(object sender, MouseEventArgs e)
        {
            var anim = new DoubleAnimation(0.0, TimeSpan.FromSeconds(0.2));
            anim.Completed += (s, ev) =>
            {
                if (!_isCustomizing) EditHint.Visibility = Visibility.Collapsed;
            };
            EditHint.BeginAnimation(TextBlock.OpacityProperty, anim);
        }

        private void ToggleCustomize(bool show)
        {
            if (show)
            {
                CustomizeDrawer.Visibility = Visibility.Visible;
                EditHint.Visibility = Visibility.Collapsed;
                _isCustomizing = true;

                DoubleAnimation anim = new DoubleAnimation
                {
                    To = 600,
                    Duration = TimeSpan.FromSeconds(0.25),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
                };
                BeginAnimation(HeightProperty, anim);
            }
            else
            {
                DoubleAnimation anim = new DoubleAnimation
                {
                    To = 220,
                    Duration = TimeSpan.FromSeconds(0.25),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
                };
                anim.Completed += (s, e) =>
                {
                    CustomizeDrawer.Visibility = Visibility.Collapsed;
                    _isCustomizing = false;
                    _settings.Save();
                };
                BeginAnimation(HeightProperty, anim);
            }
        }

        // Clock & theme handlers
        private void Font_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string fontFamily)
            {
                _settings.FontFamilyName = fontFamily;
                ApplySettings();
            }
        }

        private void Color_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string hex)
            {
                _settings.FontColorHex = hex;
                ApplySettings();
            }
        }

        private void HexInput_TextChanged(object? sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;
            string raw = HexInput.Text.Trim();
            if (raw.Equals("GRADIENT", StringComparison.OrdinalIgnoreCase) ||
                raw.Equals("GLASS", StringComparison.OrdinalIgnoreCase)) return;
            if (raw.Length == 6)
            {
                _settings.FontColorHex = "#" + raw;
                ApplySettings();
            }
        }

        private void FormatCheckbox_Changed(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _settings.Is24HourFormat = FormatCheckbox.IsChecked ?? false;
            ApplySettings();
        }

        private void SecondsCheckbox_Changed(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _settings.ShowSeconds = SecondsCheckbox.IsChecked ?? false;
            ApplySettings();
        }

        private void TopmostCheckbox_Changed(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _settings.IsTopmost = TopmostCheckbox.IsChecked ?? false;
            ApplySettings();
        }

        private void FontSizeSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            _settings.FontSize = FontSizeSlider.Value;
            if (FontSizeValueText != null)
                FontSizeValueText.Text = $"{(int)_settings.FontSize}pt";
            ApplySettings();
        }

        private void BackdropStyle_Click(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not Button btn) return;
            string style = btn.Tag as string ?? "Translucent";
            _settings.BackdropStyle = style;

            if (style == "Clear")
            {
                _settings.BackgroundOpacity = 0.0;
                _settings.AcrylicBlurEnabled = false;
            }
            else if (style == "Translucent")
            {
                _settings.BackgroundOpacity = 0.45;
                _settings.AcrylicBlurEnabled = false;
            }
            else if (style == "Acrylic")
            {
                _settings.BackgroundOpacity = 0.45;
                _settings.AcrylicBlurEnabled = true;
            }

            ApplySettings();
        }

        private void OpacitySlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            _settings.BackgroundOpacity = OpacitySlider.Value;
            if (OpacityValueText != null)
                OpacityValueText.Text = $"{(int)(_settings.BackgroundOpacity * 100)}%";
            ApplySettings();
        }

        // Widget toggle & setting handlers
        private void WidgetToggle_Changed(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _settings.ShowCalendar = CalendarToggle.IsChecked ?? false;
            _settings.ShowSystemMonitor = SystemToggle.IsChecked ?? false;
            _settings.ShowWeather = WeatherToggle.IsChecked ?? false;
            _settings.ShowWorldClock = WorldClockToggle.IsChecked ?? false;
            _settings.ShowNotes = NotesToggle.IsChecked ?? false;
            _settings.ShowTimer = TimerToggle.IsChecked ?? false;
            _settings.Save();
            SyncWidgetWindows();
        }

        private void WidgetOption_Changed(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _settings.CalendarStartMonday = CalendarMondayCheckbox.IsChecked ?? true;
            _settings.ShowCpuBar = CpuBarCheckbox.IsChecked ?? true;
            _settings.ShowRamBar = RamBarCheckbox.IsChecked ?? true;
            _settings.ShowBatteryBar = BatteryBarCheckbox.IsChecked ?? true;
            _settings.Save();
            ApplySettingsToChildWidgets();
        }

        private void ApplyWeatherCity_Click(object? sender, RoutedEventArgs e)
        {
            string city = WeatherCityInput.Text.Trim();
            if (!string.IsNullOrEmpty(city))
            {
                _settings.WeatherCity = city;
                _settings.Save();
                _weatherWindow?.ApplySettings();
                _weatherWindow?.RefreshNow();
            }
        }

        private void WeatherUnit_Changed(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _settings.WeatherUseCelsius = WeatherCelsiusCheckbox.IsChecked ?? true;
            _settings.Save();
            _weatherWindow?.RefreshNow();
        }

        private void ApplyTimerSettings_Click(object? sender, RoutedEventArgs e)
        {
            if (int.TryParse(TimerWorkInput.Text.Trim(), out int work) && work >= 1 && work <= 180)
                _settings.TimerWorkMinutes = work;
            if (int.TryParse(TimerBreakInput.Text.Trim(), out int brk) && brk >= 1 && brk <= 60)
                _settings.TimerBreakMinutes = brk;

            _settings.Save();
            _timerWindow?.ApplySettings();
        }

        private void WorldClockCity_Changed(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not CheckBox cb || cb.Tag is not string raw) return;
            string[] parts = raw.Split('|');
            if (parts.Length != 2) return;

            string label = parts[0];
            string tzId = parts[1];

            _settings.WorldClockZones.RemoveAll(z => z.TimeZoneId.Equals(tzId, StringComparison.OrdinalIgnoreCase));
            if (cb.IsChecked == true)
            {
                _settings.WorldClockZones.Add(new WorldClockEntry { Label = label, TimeZoneId = tzId });
            }

            _settings.Save();
            _worldClockWindow?.ApplySettings();
        }

        private void ResetPosition_Click(object? sender, RoutedEventArgs e)
        {
            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double screenHeight = SystemParameters.PrimaryScreenHeight;
            Left = (screenWidth - Width) / 2;
            Top = (screenHeight - Height) / 2;
            _settings.WindowX = Left;
            _settings.WindowY = Top;

            _calendarWindow?.ResetPosition();
            _systemWindow?.ResetPosition();
            _weatherWindow?.ResetPosition();
            _worldClockWindow?.ResetPosition();
            _notesWindow?.ResetPosition();
            _timerWindow?.ResetPosition();

            _settings.Save();
        }

        private void Done_Click(object? sender, RoutedEventArgs e) => ToggleCustomize(false);
        private void Customize_Click(object? sender, RoutedEventArgs e) => ToggleCustomize(true);

        private void Exit_Click(object? sender, RoutedEventArgs e)
        {
            _settings.Save();
            CloseAllChildWidgets();
            Application.Current.Shutdown();
        }
    }
}
