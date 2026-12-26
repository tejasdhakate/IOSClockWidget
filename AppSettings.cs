using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace IOSClockWidget
{
    public class NoteItem
    {
        public string Text { get; set; } = string.Empty;
        public bool IsDone { get; set; } = false;
    }

    public class WorldClockEntry
    {
        public string Label { get; set; } = string.Empty;
        public string TimeZoneId { get; set; } = string.Empty;
    }

    public class AppSettings
    {
        private static readonly string SettingsPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "settings.json"
        );

        // Core visual options (shared across all widgets)
        public string FontFamilyName { get; set; } = "Segoe UI";
        public string FontColorHex { get; set; } = "WelcomeGradient";
        public double BackgroundOpacity { get; set; } = 0.45;
        public string BackgroundTintHex { get; set; } = "#121214";
        public bool AcrylicBlurEnabled { get; set; } = false;
        public double FontSize { get; set; } = 68;
        public string BackdropStyle { get; set; } = "Translucent";

        // Clock formats & window
        public bool Is24HourFormat { get; set; } = false;
        public bool ShowSeconds { get; set; } = false;
        public bool IsTopmost { get; set; } = true;

        // Main clock position
        public double WindowX { get; set; } = -1;
        public double WindowY { get; set; } = -1;

        // Widget visibility toggles
        public bool ShowCalendar { get; set; } = true;
        public bool ShowSystemMonitor { get; set; } = true;
        public bool ShowWeather { get; set; } = true;
        public bool ShowWorldClock { get; set; } = false;
        public bool ShowNotes { get; set; } = false;
        public bool ShowTimer { get; set; } = false;

        // Calendar settings & position
        public bool CalendarStartMonday { get; set; } = true;
        public double CalendarX { get; set; } = -1;
        public double CalendarY { get; set; } = -1;

        // System Monitor settings & position
        public bool ShowCpuBar { get; set; } = true;
        public bool ShowRamBar { get; set; } = true;
        public bool ShowBatteryBar { get; set; } = true;
        public double SystemX { get; set; } = -1;
        public double SystemY { get; set; } = -1;

        // Weather settings & position
        public string WeatherCity { get; set; } = "Mumbai";
        public bool WeatherUseCelsius { get; set; } = true;
        public double WeatherX { get; set; } = -1;
        public double WeatherY { get; set; } = -1;

        // World Clock settings & position
        public List<WorldClockEntry> WorldClockZones { get; set; } = new()
        {
            new WorldClockEntry { Label = "New York", TimeZoneId = "Eastern Standard Time" },
            new WorldClockEntry { Label = "London", TimeZoneId = "GMT Standard Time" },
            new WorldClockEntry { Label = "Tokyo", TimeZoneId = "Tokyo Standard Time" }
        };
        public double WorldClockX { get; set; } = -1;
        public double WorldClockY { get; set; } = -1;

        // Notes / Reminders settings & position
        public List<NoteItem> NotesItems { get; set; } = new()
        {
            new NoteItem { Text = "Check daily schedule", IsDone = false },
            new NoteItem { Text = "Focus session", IsDone = false }
        };
        public double NotesX { get; set; } = -1;
        public double NotesY { get; set; } = -1;

        // Pomodoro / Timer settings & position
        public int TimerWorkMinutes { get; set; } = 25;
        public int TimerBreakMinutes { get; set; } = 5;
        public double TimerX { get; set; } = -1;
        public double TimerY { get; set; } = -1;

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                    if (loaded != null)
                    {
                        loaded.WorldClockZones ??= new List<WorldClockEntry>();
                        loaded.NotesItems ??= new List<NoteItem>();
                        if (string.IsNullOrWhiteSpace(loaded.WeatherCity))
                            loaded.WeatherCity = "Mumbai";
                        if (loaded.TimerWorkMinutes < 1)
                            loaded.TimerWorkMinutes = 25;
                        if (loaded.TimerBreakMinutes < 1)
                            loaded.TimerBreakMinutes = 5;
                        return loaded;
                    }
                }
            }
            catch (Exception)
            {
                // Fallback to default if load fails
            }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(this, options);
                File.WriteAllText(SettingsPath, json);
            }
            catch (Exception)
            {
                // Fail silently or handle
            }
        }
    }
}
