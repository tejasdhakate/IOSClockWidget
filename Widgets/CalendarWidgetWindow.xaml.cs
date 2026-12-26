using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace IOSClockWidget.Widgets
{
    public partial class CalendarWidgetWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly Action _onCustomize;
        private readonly Action _onHide;
        private DateTime _displayMonth;
        private bool _isInitializing = true;

        public CalendarWidgetWindow(AppSettings settings, Action onCustomize, Action onHide)
        {
            InitializeComponent();
            _settings = settings;
            _onCustomize = onCustomize;
            _onHide = onHide;
            _displayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            LocationChanged += Window_LocationChanged;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ApplySettings();
            Win32GlassHelper.RestorePosition(this, _settings.CalendarX, _settings.CalendarY, 32, 32);
            _isInitializing = false;
        }

        public void ApplySettings()
        {
            Win32GlassHelper.ApplyCardStyle(this, CardBorder, _settings);
            RenderCalendar();
        }

        public void ResetPosition()
        {
            Win32GlassHelper.RestorePosition(this, -1, -1, 32, 32);
            _settings.CalendarX = Left;
            _settings.CalendarY = Top;
        }

        private void RenderCalendar()
        {
            Brush accent = Win32GlassHelper.GetAccentBrush(_settings);
            MonthLabel.Text = _displayMonth.ToString("MMMM").ToUpper();
            MonthLabel.Foreground = accent;
            YearLabel.Text = _displayMonth.Year.ToString();

            WeekdayHeader.Children.Clear();
            string[] days = _settings.CalendarStartMonday
                ? new[] { "M", "T", "W", "T", "F", "S", "S" }
                : new[] { "S", "M", "T", "W", "T", "F", "S" };

            foreach (string d in days)
            {
                WeekdayHeader.Children.Add(new TextBlock
                {
                    Text = d,
                    Foreground = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            DaysGrid.Children.Clear();
            int firstDow = (int)_displayMonth.DayOfWeek;
            int offset = _settings.CalendarStartMonday ? (firstDow + 6) % 7 : firstDow;
            int daysInMonth = DateTime.DaysInMonth(_displayMonth.Year, _displayMonth.Month);
            DateTime today = DateTime.Today;

            for (int i = 0; i < 42; i++)
            {
                int dayNum = i - offset + 1;
                if (dayNum < 1 || dayNum > daysInMonth)
                {
                    DaysGrid.Children.Add(new Border());
                    continue;
                }

                bool isToday = _displayMonth.Year == today.Year &&
                               _displayMonth.Month == today.Month &&
                               dayNum == today.Day;

                var cell = new Border
                {
                    Width = 24,
                    Height = 24,
                    CornerRadius = new CornerRadius(12),
                    Background = isToday ? accent : Brushes.Transparent,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                cell.Child = new TextBlock
                {
                    Text = dayNum.ToString(),
                    FontSize = 11,
                    FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = isToday
                        ? new SolidColorBrush(Color.FromRgb(18, 18, 22))
                        : new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                DaysGrid.Children.Add(cell);
            }
        }

        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            _displayMonth = _displayMonth.AddMonths(-1);
            RenderCalendar();
        }

        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            _displayMonth = _displayMonth.AddMonths(1);
            RenderCalendar();
        }

        private void Today_Click(object sender, RoutedEventArgs e)
        {
            _displayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            RenderCalendar();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                Today_Click(sender, e);
                e.Handled = true;
            }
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
            _settings.CalendarX = Left;
            _settings.CalendarY = Top;
            _settings.Save();
        }

        private void Customize_Click(object sender, RoutedEventArgs e) => _onCustomize();
        private void Hide_Click(object sender, RoutedEventArgs e) => _onHide();
    }
}
