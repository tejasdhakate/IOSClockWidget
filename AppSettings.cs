using System;
using System.IO;
using System.Text.Json;

namespace IOSClockWidget
{
    public class AppSettings
    {
        private static readonly string SettingsPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, 
            "settings.json"
        );

        // Core visual options
        public string FontFamilyName { get; set; } = "Segoe UI";
        public string FontColorHex { get; set; } = "WelcomeGradient";
        public double BackgroundOpacity { get; set; } = 0.45;
        public string BackgroundTintHex { get; set; } = "#121214";
        public bool AcrylicBlurEnabled { get; set; } = false;
        public double FontSize { get; set; } = 68;
        public string BackdropStyle { get; set; } = "Translucent";
        
        // Formats & widgets
        public bool Is24HourFormat { get; set; } = false;
        public bool ShowSeconds { get; set; } = false;
        public bool IsTopmost { get; set; } = true;

        // Position
        public double WindowX { get; set; } = -1;
        public double WindowY { get; set; } = -1;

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
