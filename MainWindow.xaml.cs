using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace IOSClockWidget
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer _timer;
        private AppSettings _settings;
        private bool _isCustomizing = false;
        private bool _isInitializing = true;

        public MainWindow()
        {
            InitializeComponent();

            // Load settings
            _settings = AppSettings.Load();

            // Set up 100ms clock loop (fast enough to support seconds updating smoothly)
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();

            // Register location change tracking
            this.LocationChanged += Window_LocationChanged;

            // Register hover hint triggers
            this.MouseEnter += MainWindow_MouseEnter;
            this.MouseLeave += MainWindow_MouseLeave;
        }

        private void Window_Loaded(object? sender, RoutedEventArgs e)
        {
            // Apply loaded settings
            ApplySettings();

            // Restore position
            if (_settings.WindowX >= 0 && _settings.WindowY >= 0)
            {
                // Ensure coordinates are on screen
                if (_settings.WindowX < SystemParameters.VirtualScreenWidth &&
                    _settings.WindowY < SystemParameters.VirtualScreenHeight)
                {
                    this.Left = _settings.WindowX;
                    this.Top = _settings.WindowY;
                }
            }

            // Enable acrylic/blur behind the window
            if (_settings.AcrylicBlurEnabled && _settings.BackgroundOpacity > 0.05)
            {
                EnableAcrylicBlur();
            }
            else
            {
                DisableAcrylicBlur();
            }

            _isInitializing = false;
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            UpdateClock();
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            
            // Format date like iOS (e.g. "TUESDAY, JULY 28")
            DateText.Text = now.ToString("dddd, MMMM d").ToUpper();

            // Time format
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
            
            // Keep date text in a clean, legible sans-serif font at all times (like iOS does)
            DateText.FontFamily = new FontFamily("Segoe UI Semibold, SF Pro Text, Arial, sans-serif");

            // 2. Color
            try
            {
                if (_settings.FontColorHex.Equals("WelcomeGradient", StringComparison.OrdinalIgnoreCase))
                {
                    // Create the beautiful gradient brush matching the "welcome" design
                    var gradient = new LinearGradientBrush
                    {
                        StartPoint = new Point(0, 0),
                        EndPoint = new Point(1, 0)
                    };
                    gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#F3E9C4"), 0.0));
                    gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#75D2FA"), 0.55));
                    gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#007AFF"), 1.0));

                    ClockText.Foreground = gradient;

                    // Keep date text as a highly legible solid color matching the core gradient tint (teal/cyan)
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
                    // Translucent base color for 3D liquid glass specular/shadow reflection overlay
                    ClockText.Foreground = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255));
                    DateText.Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255));
                    SecondsText.Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255));
                }
                else
                {
                    var color = (Color)ColorConverter.ConvertFromString(_settings.FontColorHex);
                    var brush = new SolidColorBrush(color);
                    ClockText.Foreground = brush;
                    DateText.Foreground = new SolidColorBrush(Color.FromArgb(
                        (byte)(color.A * 0.85), // slightly transparent for iOS secondary text
                        color.R,
                        color.G,
                        color.B
                    ));
                    SecondsText.Foreground = new SolidColorBrush(Color.FromArgb(
                        (byte)(color.A * 0.7),
                        color.R,
                        color.G,
                        color.B
                    ));
                }
            }
            catch
            {
                // Fallback to white if hex is invalid
                ClockText.Foreground = Brushes.White;
                DateText.Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255));
                SecondsText.Foreground = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));
            }

            // 3. UI control states in customization drawer
            FormatCheckbox.IsChecked = _settings.Is24HourFormat;
            SecondsCheckbox.IsChecked = _settings.ShowSeconds;
            TopmostCheckbox.IsChecked = _settings.IsTopmost;
            this.Topmost = _settings.IsTopmost;
            
            if (_settings.FontColorHex.Equals("WelcomeGradient", StringComparison.OrdinalIgnoreCase))
            {
                HexInput.Text = "GRADIENT";
            }
            else if (_settings.FontColorHex.Equals("ClearGlass", StringComparison.OrdinalIgnoreCase))
            {
                HexInput.Text = "GLASS";
            }
            else
            {
                HexInput.Text = _settings.FontColorHex.TrimStart('#');
            }

            // Sliders and backdrop styles
            OpacitySlider.Value = _settings.BackgroundOpacity;
            OpacityValueText.Text = $"{(int)(_settings.BackgroundOpacity * 100)}%";
            
            FontSizeSlider.Value = _settings.FontSize;
            FontSizeValueText.Text = $"{(int)_settings.FontSize}pt";
            ClockText.FontSize = _settings.FontSize;

            var activeBg = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255));
            var inactiveBg = new SolidColorBrush(Color.FromArgb(34, 255, 255, 255));
            if (BackdropClearBtn != null) BackdropClearBtn.Background = _settings.BackdropStyle == "Clear" ? activeBg : inactiveBg;
            if (BackdropTranslucentBtn != null) BackdropTranslucentBtn.Background = _settings.BackdropStyle == "Translucent" ? activeBg : inactiveBg;
            if (BackdropAcrylicBtn != null) BackdropAcrylicBtn.Background = _settings.BackdropStyle == "Acrylic" ? activeBg : inactiveBg;

            // 4. Background and Opacity
            try
            {
                var bgColor = (Color)ColorConverter.ConvertFromString(_settings.BackgroundTintHex);
                byte alpha = (byte)(_settings.BackgroundOpacity * 255);
                MainBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, bgColor.R, bgColor.G, bgColor.B));
            }
            catch
            {
                MainBorder.Background = new SolidColorBrush(Color.FromArgb(180, 20, 20, 22));
            }

            // Adjust border and shadow based on background opacity
            if (_settings.BackgroundOpacity <= 0.05)
            {
                MainBorder.BorderThickness = new Thickness(0);
                MainBorder.Background = Brushes.Transparent;
                
                // Maximize text shadow for readability on desktop wallpapers
                if (TextShadow != null)
                {
                    TextShadow.Opacity = 0.7;
                    TextShadow.BlurRadius = 12;
                }
            }
            else
            {
                MainBorder.BorderThickness = new Thickness(1.2);
                
                // Subtle text shadow since background card is active
                if (TextShadow != null)
                {
                    TextShadow.Opacity = 0.3;
                    TextShadow.BlurRadius = 6;
                }
            }

            // Manage Win32 composition blur
            if (!_isInitializing)
            {
                if (_settings.AcrylicBlurEnabled && _settings.BackgroundOpacity > 0.05)
                {
                    EnableAcrylicBlur();
                }
                else
                {
                    DisableAcrylicBlur();
                }
            }

            UpdateClock();
        }

        // Window dragging logic
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && !_isCustomizing)
            {
                this.DragMove();
            }
        }

        private void ClockFaceArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Allows double-click to customize
            if (e.ClickCount == 2)
            {
                ToggleCustomize(!_isCustomizing);
            }
        }

        private void Window_LocationChanged(object? sender, EventArgs e)
        {
            if (!_isInitializing && !_isCustomizing)
            {
                _settings.WindowX = this.Left;
                _settings.WindowY = this.Top;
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
            anim.Completed += (s, ev) => {
                if (!_isCustomizing) EditHint.Visibility = Visibility.Collapsed;
            };
            EditHint.BeginAnimation(TextBlock.OpacityProperty, anim);
        }

        // Toggle the iOS customize drawer with size animation
        private void ToggleCustomize(bool show)
        {
            if (show)
            {
                CustomizeDrawer.Visibility = Visibility.Visible;
                EditHint.Visibility = Visibility.Collapsed;
                _isCustomizing = true;

                DoubleAnimation anim = new DoubleAnimation
                {
                    To = 450, // Expanded slightly to fit font size and backdrop style rows
                    Duration = TimeSpan.FromSeconds(0.25),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
                };
                this.BeginAnimation(Window.HeightProperty, anim);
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
                    // Save window size and settings
                    _settings.Save();
                };
                this.BeginAnimation(Window.HeightProperty, anim);
            }
        }

        // Customization event handlers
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
                string cleanHex = "#" + raw;
                _settings.FontColorHex = cleanHex;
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
            {
                FontSizeValueText.Text = $"{(int)_settings.FontSize}pt";
            }
            ApplySettings();
        }

        private void BackdropStyle_Click(object? sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not Button btn) return;
            string style = btn.Tag as string ?? "Translucent";
            _settings.BackdropStyle = style;
            
            // Sync opacity and blur based on backdrop style click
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
            {
                OpacityValueText.Text = $"{(int)(_settings.BackgroundOpacity * 100)}%";
            }
            ApplySettings();
        }

        private void ResetPosition_Click(object? sender, RoutedEventArgs e)
        {
            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double screenHeight = SystemParameters.PrimaryScreenHeight;
            this.Left = (screenWidth - this.Width) / 2;
            this.Top = (screenHeight - this.Height) / 2;
            _settings.WindowX = this.Left;
            _settings.WindowY = this.Top;
            _settings.Save();
        }

        private void Done_Click(object? sender, RoutedEventArgs e)
        {
            ToggleCustomize(false);
        }

        private void Customize_Click(object? sender, RoutedEventArgs e)
        {
            ToggleCustomize(true);
        }

        private void Exit_Click(object? sender, RoutedEventArgs e)
        {
            _settings.Save();
            Application.Current.Shutdown();
        }

        #region Win32 Acrylic Glass Interop

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public WindowCompositionAttribute Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        private enum WindowCompositionAttribute
        {
            WCA_ACCENT_POLICY = 19
        }

        private enum AccentState
        {
            ACCENT_DISABLED = 0,
            ACCENT_ENABLE_GRADIENT = 1,
            ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
            ACCENT_ENABLE_BLURBEHIND = 3,
            ACCENT_ENABLE_ACRYLICBLURBEHIND = 4
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public AccentState AccentState;
            public int AccentFlags;
            public int GradientColor; // ABGR Tint
            public int AnimationId;
        }

        private void EnableAcrylicBlur()
        {
            try
            {
                var windowHelper = new WindowInteropHelper(this);
                
                // 0x66000000 -> 40% opacity black tint (ABGR format)
                var accent = new AccentPolicy
                {
                    AccentState = AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                    GradientColor = 0x55111111 // 33% gray-black tint
                };

                var accentSize = Marshal.SizeOf(accent);
                var accentPtr = Marshal.AllocHGlobal(accentSize);
                Marshal.StructureToPtr(accent, accentPtr, false);

                var data = new WindowCompositionAttributeData
                {
                    Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                    SizeOfData = accentSize,
                    Data = accentPtr
                };

                SetWindowCompositionAttribute(windowHelper.Handle, ref data);
                Marshal.FreeHGlobal(accentPtr);
            }
            catch (Exception)
            {
                // Fallback gracefully if Win32 Acrylic is not supported (e.g. older Windows versions or non-Windows runtimes)
                MainBorder.Background = new SolidColorBrush(Color.FromArgb(180, 20, 20, 22));
            }
        }

        private void DisableAcrylicBlur()
        {
            try
            {
                var windowHelper = new WindowInteropHelper(this);
                var accent = new AccentPolicy
                {
                    AccentState = AccentState.ACCENT_DISABLED
                };

                var accentSize = Marshal.SizeOf(accent);
                var accentPtr = Marshal.AllocHGlobal(accentSize);
                Marshal.StructureToPtr(accent, accentPtr, false);

                var data = new WindowCompositionAttributeData
                {
                    Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                    SizeOfData = accentSize,
                    Data = accentPtr
                };

                SetWindowCompositionAttribute(windowHelper.Handle, ref data);
                Marshal.FreeHGlobal(accentPtr);
            }
            catch (Exception) { }
        }

        #endregion
    }
}