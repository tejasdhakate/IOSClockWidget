using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace IOSClockWidget.Widgets
{
    public partial class WeatherWidgetWindow : Window
    {
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
        private readonly AppSettings _settings;
        private readonly Action _onCustomize;
        private readonly Action _onHide;
        private readonly DispatcherTimer _refreshTimer;
        private string _lastCity = string.Empty;
        private bool _isInitializing = true;

        public WeatherWidgetWindow(AppSettings settings, Action onCustomize, Action onHide)
        {
            InitializeComponent();
            _settings = settings;
            _onCustomize = onCustomize;
            _onHide = onHide;

            _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(30) };
            _refreshTimer.Tick += async (s, e) => await FetchWeatherAsync();
            LocationChanged += Window_LocationChanged;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ApplySettings();
            Win32GlassHelper.RestorePosition(
                this,
                _settings.WeatherX,
                _settings.WeatherY,
                SystemParameters.PrimaryScreenWidth - Width - 32,
                32
            );
            _isInitializing = false;
            await FetchWeatherAsync();
            _refreshTimer.Start();
        }

        protected override void OnClosed(EventArgs e)
        {
            _refreshTimer.Stop();
            base.OnClosed(e);
        }

        public void ApplySettings()
        {
            Win32GlassHelper.ApplyCardStyle(this, CardBorder, _settings);
            CityText.Text = string.IsNullOrWhiteSpace(_settings.WeatherCity) ? "Mumbai" : _settings.WeatherCity;
            CityText.Foreground = Win32GlassHelper.GetAccentBrush(_settings);

            if (!_isInitializing && !string.Equals(_lastCity, CityText.Text, StringComparison.OrdinalIgnoreCase))
            {
                _ = FetchWeatherAsync();
            }
        }

        public void RefreshNow()
        {
            _ = FetchWeatherAsync();
        }

        public void ResetPosition()
        {
            Win32GlassHelper.RestorePosition(
                this, -1, -1,
                SystemParameters.PrimaryScreenWidth - Width - 32,
                32
            );
            _settings.WeatherX = Left;
            _settings.WeatherY = Top;
        }

        private async Task FetchWeatherAsync()
        {
            string city = string.IsNullOrWhiteSpace(_settings.WeatherCity) ? "Mumbai" : _settings.WeatherCity.Trim();
            _lastCity = city;
            CityText.Text = city;
            ConditionText.Text = "Updating...";

            try
            {
                string url = $"https://wttr.in/{Uri.EscapeDataString(city)}?format=j1";
                string json = await Http.GetStringAsync(url);
                using JsonDocument doc = JsonDocument.Parse(json);
                var current = doc.RootElement.GetProperty("current_condition")[0];

                string temp = _settings.WeatherUseCelsius
                    ? current.GetProperty("temp_C").GetString() ?? "--"
                    : current.GetProperty("temp_F").GetString() ?? "--";
                string unit = _settings.WeatherUseCelsius ? "°C" : "°F";
                string desc = current.GetProperty("weatherDesc")[0].GetProperty("value").GetString() ?? "";
                string humidity = current.GetProperty("humidity").GetString() ?? "--";
                string wind = current.GetProperty("windspeedKmph").GetString() ?? "--";

                TempText.Text = $"{temp}{unit}";
                ConditionText.Text = desc;
                ExtraText.Text = $"💧{humidity}%  {wind} km/h";
                IconText.Text = GetWeatherGlyph(desc);
            }
            catch
            {
                TempText.Text = "--°";
                ConditionText.Text = "Offline / Check city";
                ExtraText.Text = "";
                IconText.Text = "☁";
            }
        }

        private static string GetWeatherGlyph(string desc)
        {
            string d = desc.ToLowerInvariant();
            if (d.Contains("thunder") || d.Contains("storm")) return "⛈";
            if (d.Contains("snow") || d.Contains("sleet") || d.Contains("ice")) return "❄";
            if (d.Contains("rain") || d.Contains("drizzle") || d.Contains("shower")) return "🌧";
            if (d.Contains("sun") || d.Contains("clear")) return "☀";
            if (d.Contains("partly") || d.Contains("cloud")) return "⛅";
            if (d.Contains("fog") || d.Contains("mist") || d.Contains("haze")) return "🌫";
            return "☁";
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => _ = FetchWeatherAsync();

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
            _settings.WeatherX = Left;
            _settings.WeatherY = Top;
            _settings.Save();
        }

        private void Customize_Click(object sender, RoutedEventArgs e) => _onCustomize();
        private void Hide_Click(object sender, RoutedEventArgs e) => _onHide();
    }
}
