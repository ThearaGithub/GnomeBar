using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;

namespace GnomeBar
{
    internal sealed class BarManager : IDisposable
    {
        private readonly List<BarWindow> _bars = new List<BarWindow>();
        private TrayIcon _tray;
        private CalendarPopup _calendar;
        private QuickSettingsPopup _quick;
        private PowerPopup _power;
        private DispatcherTimer _fullscreenTimer;
        private bool _barsVisible = true;
        private bool _disposed;

        public bool BarsVisible
        {
            get { return _barsVisible; }
        }

        public void Start()
        {
            CreateBars();

            _tray = new TrayIcon(this);

            _fullscreenTimer = new DispatcherTimer();
            _fullscreenTimer.Interval = TimeSpan.FromMilliseconds(500);
            _fullscreenTimer.Tick += OnFullscreenTick;
            _fullscreenTimer.Start();

            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        private void CreateBars()
        {
            WinForms.Screen[] screens = WinForms.Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                try
                {
                    BarWindow bar = new BarWindow(this, screens[i]);
                    _bars.Add(bar);
                    bar.Show();

                    if (!_barsVisible)
                    {
                        bar.SetUserHidden(true);
                    }
                }
                catch (Exception ex)
                {
                    Program.Log(ex);
                }
            }
        }

        private void CloseBars()
        {
            for (int i = 0; i < _bars.Count; i++)
            {
                try
                {
                    _bars[i].DisposeWindow();
                }
                catch (Exception ex)
                {
                    Program.Log(ex);
                }
            }
            _bars.Clear();
        }

        private void OnFullscreenTick(object sender, EventArgs e)
        {
            bool anyFullscreen = false;

            for (int i = 0; i < _bars.Count; i++)
            {
                BarWindow bar = _bars[i];
                bool fullscreen = Native.IsFullscreenOnScreen(bar.Screen);
                bar.SetFullscreenHidden(fullscreen);
                if (fullscreen)
                {
                    anyFullscreen = true;
                }
            }

            if (anyFullscreen)
            {
                HidePopups();
            }
        }

        public void ToggleCalendar(BarWindow bar)
        {
            if (_calendar != null && _calendar.IsOpen)
            {
                _calendar.Dismiss();
                return;
            }

            HidePopups();

            if (_calendar == null)
            {
                _calendar = new CalendarPopup();
            }

            _calendar.ShowAt(bar.ClockCenterX, bar.BottomY, bar.Screen);
        }

        public void ToggleQuickSettings(BarWindow bar)
        {
            if (_quick != null && _quick.IsOpen)
            {
                _quick.Dismiss();
                return;
            }

            HidePopups();

            if (_quick == null)
            {
                _quick = new QuickSettingsPopup(this);
            }

            _quick.SetScreen(bar.Screen);
            _quick.ShowAt(bar.StatusCenterX, bar.BottomY, bar.Screen);
        }

        public void TogglePowerMenu(BarWindow bar)
        {
            if (_power != null && _power.IsOpen)
            {
                _power.Dismiss();
                return;
            }

            HidePopups();

            if (_power == null)
            {
                _power = new PowerPopup();
            }

            _power.ShowAt(bar.PowerCenterX, bar.BottomY, bar.Screen);
        }

        public void ShowPowerMenuAt(double x, double y, WinForms.Screen screen)
        {
            HidePopups();

            if (screen == null)
            {
                screen = WinForms.Screen.FromPoint(new System.Drawing.Point((int)x, (int)y));
            }

            if (_power == null)
            {
                _power = new PowerPopup();
            }

            _power.ShowAt(x, y, screen);
        }

        public void ShowQuickSettingsFromTray()
        {
            WinForms.Screen screen = WinForms.Screen.PrimaryScreen;
            BarWindow bar = FindBar(screen);

            if (_quick != null && _quick.IsOpen)
            {
                _quick.Dismiss();
                return;
            }

            HidePopups();

            if (_quick == null)
            {
                _quick = new QuickSettingsPopup(this);
            }

            double anchor = bar != null ? bar.StatusCenterX : screen.WorkingArea.Right - 180;
            double top = bar != null ? bar.BottomY : screen.WorkingArea.Top;

            _quick.SetScreen(screen);
            _quick.ShowAt(anchor, top, screen);
        }

        public void ShowCalendarFromTray()
        {
            WinForms.Screen screen = WinForms.Screen.PrimaryScreen;
            BarWindow bar = FindBar(screen);

            if (_calendar != null && _calendar.IsOpen)
            {
                _calendar.Dismiss();
                return;
            }

            HidePopups();

            if (_calendar == null)
            {
                _calendar = new CalendarPopup();
            }

            double anchor = bar != null ? bar.ClockCenterX : screen.Bounds.Left + screen.Bounds.Width / 2.0;
            double top = bar != null ? bar.BottomY : screen.WorkingArea.Top;

            _calendar.ShowAt(anchor, top, screen);
        }

        private BarWindow FindBar(WinForms.Screen screen)
        {
            for (int i = 0; i < _bars.Count; i++)
            {
                BarWindow bar = _bars[i];
                if (bar.Screen.DeviceName == screen.DeviceName)
                {
                    return bar;
                }
            }

            return _bars.Count > 0 ? _bars[0] : null;
        }

        public void HidePopups()
        {
            if (_calendar != null)
            {
                _calendar.Dismiss();
            }
            if (_quick != null)
            {
                _quick.Dismiss();
            }
            if (_power != null)
            {
                _power.Dismiss();
            }
        }

        public void ToggleBarsVisible()
        {
            _barsVisible = !_barsVisible;

            for (int i = 0; i < _bars.Count; i++)
            {
                _bars[i].SetUserHidden(!_barsVisible);
            }

            if (!_barsVisible)
            {
                HidePopups();
                if (_tray != null)
                {
                    _tray.ShowHiddenNotice();
                }
            }

            if (_tray != null)
            {
                _tray.SyncMenu();
            }
        }

        public void HideBarFromMenu()
        {
            if (_barsVisible)
            {
                ToggleBarsVisible();
            }
        }

        public void ToggleAutostart()
        {
            StartupManager.SetEnabled(!StartupManager.IsEnabled);
            NotifyAutostartChanged();
        }

        public void NotifyAutostartChanged()
        {
            if (_tray != null)
            {
                _tray.SyncMenu();
            }
        }

        public void NotifyVolumeChanged()
        {
        }

        public void Restart()
        {
            string exe = StartupManager.ExecutablePath;
            Dispose();

            try
            {
                ProcessStartInfo info = new ProcessStartInfo("cmd.exe",
                    "/c ping -n 2 127.0.0.1 >nul & \"" + exe + "\"");
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                Program.Log(ex);
            }

            if (Application.Current != null)
            {
                Application.Current.Shutdown();
            }
        }

        public void Exit()
        {
            Dispose();

            if (Application.Current != null)
            {
                Application.Current.Shutdown();
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            Application app = Application.Current;
            if (app == null)
            {
                return;
            }

            app.Dispatcher.BeginInvoke(new Action(delegate
            {
                if (_disposed)
                {
                    return;
                }

                HidePopups();
                CloseBars();
                CreateBars();
            }));
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            try
            {
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            }
            catch
            {
            }

            if (_fullscreenTimer != null)
            {
                _fullscreenTimer.Stop();
                _fullscreenTimer = null;
            }

            HidePopups();

            CloseBars();

            if (_calendar != null)
            {
                _calendar.Close();
                _calendar = null;
            }
            if (_quick != null)
            {
                _quick.Close();
                _quick = null;
            }
            if (_power != null)
            {
                _power.Close();
                _power = null;
            }

            if (_tray != null)
            {
                _tray.Dispose();
                _tray = null;
            }
        }
    }
}
