using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace IOSClockWidget.Widgets
{
    public partial class WorldClockWidgetWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly Action _onCustomize;
        private readonly Action _onHide;
        private readonly DispatcherTimer _timer;
        private bool _isInitializing = true;

        public WorldClockWidgetWindow(AppSettings settings, Action onCustomize, Action onHide)
        {
            InitializeComponent();
            _settings = settings;
            _onCustomize = onCustomize;
            _onHide = onHide;

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (s, e) => RenderZones();
            LocationChanged += Window_LocationChanged;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ApplySettings();
            Win32GlassHelper.RestorePosition(
                this,
                _settings.WorldClockX,
                _settings.WorldClockY,
                SystemParameters.PrimaryScreenWidth - Width - 32,
                204
            );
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
            RenderZones();
        }

        public void ResetPosition()
        {
            Win32GlassHelper.RestorePosition(
                this, -1, -1,
                SystemParameters.PrimaryScreenWidth - Width - 32,
                204
            );
            _settings.WorldClockX = Left;
            _settings.WorldClockY = Top;
        }

        private void RenderZones()
        {
            ZonesPanel.Children.Clear();

            if (_settings.WorldClockZones.Count == 0)
            {
                ZonesPanel.Children.Add(new TextBlock
                {
                    Text = "Select cities in Customize",
                    Foreground = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
                    FontSize = 11,
                    Margin = new Thickness(0, 4, 0, 4)
                });
                Height = 90;
                return;
            }

            DateTime localNow = DateTime.Now;
            string fmt = _settings.Is24HourFormat ? "HH:mm" : "h:mm tt";

            foreach (var entry in _settings.WorldClockZones)
            {
                string timeText = "--:--";
                string dayNote = "";
                try
                {
                    TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(entry.TimeZoneId);
                    DateTime remoteNow = TimeZoneInfo.ConvertTime(DateTime.UtcNow, tz);
                    timeText = remoteNow.ToString(fmt);
                    int dayDiff = (remoteNow.Date - localNow.Date).Days;
                    dayNote = dayDiff switch
                    {
                        1 => "Tomorrow",
                        -1 => "Yesterday",
                        _ => "Today"
                    };
                }
                catch
                {
                    dayNote = "Invalid TZ";
                }

                var row = new Grid { Margin = new Thickness(0, 3, 0, 5) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var leftStack = new StackPanel();
                leftStack.Children.Add(new TextBlock
                {
                    Text = entry.Label,
                    Foreground = Brushes.White,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold
                });
                leftStack.Children.Add(new TextBlock
                {
                    Text = dayNote,
                    Foreground = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
                    FontSize = 9.5
                });

                var timeBlock = new TextBlock
                {
                    Text = timeText,
                    Foreground = Brushes.White,
                    FontSize = _settings.Is24HourFormat ? 18 : 14,
                    FontWeight = FontWeights.Light,
                    VerticalAlignment = VerticalAlignment.Center
                };

                Grid.SetColumn(leftStack, 0);
                Grid.SetColumn(timeBlock, 1);
                row.Children.Add(leftStack);
                row.Children.Add(timeBlock);

                ZonesPanel.Children.Add(row);
            }

            Height = Math.Max(105, 62 + (_settings.WorldClockZones.Count * 38));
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
            _settings.WorldClockX = Left;
            _settings.WorldClockY = Top;
            _settings.Save();
        }

        private void Customize_Click(object sender, RoutedEventArgs e) => _onCustomize();
        private void Hide_Click(object sender, RoutedEventArgs e) => _onHide();
    }
}
