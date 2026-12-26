using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace IOSClockWidget
{
    public static class Win32GlassHelper
    {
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

        public static void SetAcrylicBlur(Window window, bool enable)
        {
            try
            {
                var windowHelper = new WindowInteropHelper(window);
                if (windowHelper.Handle == IntPtr.Zero) return;

                var accent = enable
                    ? new AccentPolicy
                    {
                        AccentState = AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                        GradientColor = 0x55111111
                    }
                    : new AccentPolicy
                    {
                        AccentState = AccentState.ACCENT_DISABLED
                    };

                var accentSize = Marshal.SizeOf(accent);
                var accentPtr = Marshal.AllocHGlobal(accentSize);
                try
                {
                    Marshal.StructureToPtr(accent, accentPtr, false);
                    var data = new WindowCompositionAttributeData
                    {
                        Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                        SizeOfData = accentSize,
                        Data = accentPtr
                    };
                    SetWindowCompositionAttribute(windowHelper.Handle, ref data);
                }
                finally
                {
                    Marshal.FreeHGlobal(accentPtr);
                }
            }
            catch
            {
                // Ignore on unsupported runtimes
            }
        }

        #endregion

        #region Shared Widget Styling

        public static Brush GetAccentBrush(AppSettings settings)
        {
            try
            {
                if (settings.FontColorHex.Equals("WelcomeGradient", StringComparison.OrdinalIgnoreCase))
                {
                    return new SolidColorBrush(Color.FromRgb(0x75, 0xD2, 0xFA));
                }
                if (settings.FontColorHex.Equals("ClearGlass", StringComparison.OrdinalIgnoreCase))
                {
                    return new SolidColorBrush(Color.FromArgb(230, 255, 255, 255));
                }
                var color = (Color)ColorConverter.ConvertFromString(settings.FontColorHex);
                return new SolidColorBrush(color);
            }
            catch
            {
                return new SolidColorBrush(Color.FromRgb(0x75, 0xD2, 0xFA));
            }
        }

        public static void ApplyCardStyle(Window window, Border cardBorder, AppSettings settings)
        {
            window.Topmost = settings.IsTopmost;

            if (settings.BackgroundOpacity <= 0.05)
            {
                cardBorder.BorderThickness = new Thickness(0);
                cardBorder.Background = Brushes.Transparent;
                SetAcrylicBlur(window, false);
            }
            else
            {
                try
                {
                    var bgColor = (Color)ColorConverter.ConvertFromString(settings.BackgroundTintHex);
                    byte alpha = (byte)(settings.BackgroundOpacity * 255);
                    cardBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, bgColor.R, bgColor.G, bgColor.B));
                }
                catch
                {
                    cardBorder.Background = new SolidColorBrush(Color.FromArgb(140, 18, 18, 20));
                }
                cardBorder.BorderThickness = new Thickness(1.2);
                SetAcrylicBlur(window, settings.AcrylicBlurEnabled);
            }
        }

        public static void RestorePosition(Window window, double savedX, double savedY, double defaultX, double defaultY)
        {
            if (savedX >= 0 && savedY >= 0 &&
                savedX < SystemParameters.VirtualScreenWidth - 40 &&
                savedY < SystemParameters.VirtualScreenHeight - 40)
            {
                window.Left = savedX;
                window.Top = savedY;
            }
            else
            {
                window.Left = Math.Max(16, Math.Min(defaultX, SystemParameters.PrimaryScreenWidth - window.Width - 16));
                window.Top = Math.Max(16, Math.Min(defaultY, SystemParameters.PrimaryScreenHeight - window.Height - 16));
            }
        }

        #endregion

        #region System Telemetry (CPU, RAM, Battery)

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
            public ulong ToUInt64() => ((ulong)dwHighDateTime << 32) | dwLowDateTime;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        private static ulong _prevIdle;
        private static ulong _prevKernel;
        private static ulong _prevUser;
        private static bool _cpuInitialized;

        public static double GetCpuUsagePercent()
        {
            try
            {
                if (!GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user))
                    return 0;

                ulong i = idle.ToUInt64();
                ulong k = kernel.ToUInt64();
                ulong u = user.ToUInt64();

                if (!_cpuInitialized)
                {
                    _prevIdle = i;
                    _prevKernel = k;
                    _prevUser = u;
                    _cpuInitialized = true;
                    return 0;
                }

                ulong idleDiff = i - _prevIdle;
                ulong kernelDiff = k - _prevKernel;
                ulong userDiff = u - _prevUser;

                _prevIdle = i;
                _prevKernel = k;
                _prevUser = u;

                ulong total = kernelDiff + userDiff;
                if (total == 0) return 0;

                double usage = (double)(total - idleDiff) / total * 100.0;
                return Math.Clamp(usage, 0, 100);
            }
            catch
            {
                return 0;
            }
        }

        public static (double Percent, double UsedGb, double TotalGb) GetMemoryUsage()
        {
            try
            {
                var mem = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(mem) && mem.ullTotalPhys > 0)
                {
                    double totalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    double usedGb = (mem.ullTotalPhys - mem.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
                    return (mem.dwMemoryLoad, usedGb, totalGb);
                }
            }
            catch { }
            return (0, 0, 0);
        }

        public static (int Percent, bool IsCharging, bool HasBattery) GetBatteryStatus()
        {
            try
            {
                if (GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps))
                {
                    bool hasBattery = sps.BatteryFlag != 128 && sps.BatteryLifePercent != 255;
                    bool isCharging = sps.ACLineStatus == 1;
                    int pct = hasBattery ? Math.Clamp((int)sps.BatteryLifePercent, 0, 100) : 100;
                    return (pct, isCharging, hasBattery);
                }
            }
            catch { }
            return (100, false, false);
        }

        #endregion
    }
}
