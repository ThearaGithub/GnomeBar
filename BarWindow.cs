using System;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;

namespace GnomeBar
{
    internal sealed class BarWindow : Window
    {
        private readonly BarManager _manager;
        private readonly WinForms.Screen _screen;
        private readonly Border _rootBorder;
        private readonly TextBlock _clockBlock;
        private readonly TextBlock _wifiIcon;
        private readonly TextBlock _volumeIcon;
        private readonly TextBlock _batteryIcon;
        private readonly TextBlock _batteryText;
        private readonly Border _statusPill;
        private readonly Border _powerButton;
        private readonly DispatcherTimer _timer;

        private IntPtr _handle;
        private Native.AppBar _appBar;
        private int _barPixels;
        private double _scale = 1.0;
        private bool _hiddenByFullscreen;
        private bool _hiddenByUser;
        private bool _isHidden;
        private int _tick;
        private string _lastClock;

        public BarWindow(BarManager manager, WinForms.Screen screen)
        {
            _manager = manager;
            _screen = screen;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;
            FontFamily = Theme.UiFont;
            Foreground = Theme.TextBrush;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            Left = 0;
            Top = 0;
            Width = 400;
            Height = Theme.BarHeight;

            _clockBlock = Theme.TextBlock("", 13, FontWeights.Medium, Theme.TextBrush);
            _clockBlock.TextAlignment = TextAlignment.Center;

            _wifiIcon = Theme.Icon("\uF1EB", 14);
            _wifiIcon.Margin = new Thickness(0, 0, 8, 0);

            _volumeIcon = Theme.Icon("\uF028", 14);

            _batteryIcon = Theme.Icon("\uF240", 13);
            _batteryIcon.Margin = new Thickness(9, 0, 0, 0);

            _batteryText = Theme.TextBlock("", 11, FontWeights.Medium, Theme.MutedBrush);
            _batteryText.Margin = new Thickness(4, 0, 0, 0);
            _batteryText.MinWidth = 28;

            Border statusPill;
            Border powerButton;
            _rootBorder = BuildRoot(out statusPill, out powerButton);
            _statusPill = statusPill;
            _powerButton = powerButton;
            Content = _rootBorder;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += OnTick;
            _timer.Start();

            UpdateClock();
            UpdateBattery();
            UpdateNetwork();
            UpdateVolume();

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            DpiChanged += OnDpiChanged;
            Closed += delegate { _timer.Stop(); };
        }

        public WinForms.Screen Screen
        {
            get { return _screen; }
        }

        public double BottomY
        {
            get { return _screen.Bounds.Top + _barPixels; }
        }

        public double ClockCenterX
        {
            get
            {
                Point point = _clockBlock.PointToScreen(
                    new Point(_clockBlock.ActualWidth / 2, 0));
                return point.X;
            }
        }

        public double StatusCenterX
        {
            get
            {
                Point point = _statusPill.PointToScreen(
                    new Point(_statusPill.ActualWidth / 2, 0));
                return point.X;
            }
        }

        public double PowerCenterX
        {
            get
            {
                Point point = _powerButton.PointToScreen(
                    new Point(_powerButton.ActualWidth / 2, 0));
                return point.X;
            }
        }

        private Border BuildRoot(out Border statusPill, out Border powerButton)
        {
            Border root = new Border();
            root.Background = Theme.BarSolidBrush;
            root.BorderBrush = Theme.DividerBrush;
            root.BorderThickness = new Thickness(0, 0, 0, 1);
            root.Padding = new Thickness(10, 0, 10, 0);
            root.ContextMenu = BuildContextMenu();

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border activities = Theme.Clickable(
                Theme.TextBlock("Activities", 13, FontWeights.SemiBold, Theme.TextBrush),
                OpenTaskView,
                new Thickness(10, 3, 10, 3), 6);
            activities.HorizontalAlignment = HorizontalAlignment.Left;
            activities.ToolTip = "Open Task View";
            Grid.SetColumn(activities, 0);
            grid.Children.Add(activities);

            Border clock = Theme.Clickable(
                _clockBlock,
                delegate { _manager.ToggleCalendar(this); },
                new Thickness(12, 3, 12, 3), 6);
            clock.ToolTip = "Calendar";
            Grid.SetColumn(clock, 1);
            grid.Children.Add(clock);

            StackPanel right = new StackPanel();
            right.Orientation = Orientation.Horizontal;
            right.HorizontalAlignment = HorizontalAlignment.Right;
            right.VerticalAlignment = VerticalAlignment.Center;

            StackPanel statusContent = new StackPanel();
            statusContent.Orientation = Orientation.Horizontal;
            statusContent.VerticalAlignment = VerticalAlignment.Center;
            statusContent.Children.Add(_wifiIcon);
            statusContent.Children.Add(_volumeIcon);
            statusContent.Children.Add(_batteryIcon);
            statusContent.Children.Add(_batteryText);
            TextBlock chevron = Theme.Fluent("\uE70E", 9, Theme.MutedBrush);
            chevron.Margin = new Thickness(7, 1, 0, 0);
            statusContent.Children.Add(chevron);

            Border status = Theme.Clickable(statusContent,
                delegate { _manager.ToggleQuickSettings(this); },
                new Thickness(9, 3, 8, 3), 7);
            status.ToolTip = "Quick settings";
            right.Children.Add(status);

            Border power = Theme.Clickable(
                Theme.Icon("\uF011", 13),
                delegate { _manager.TogglePowerMenu(this); },
                new Thickness(9, 3, 9, 3), 7);
            power.ToolTip = "Power";
            right.Children.Add(power);

            Grid.SetColumn(right, 2);
            grid.Children.Add(right);

            root.Child = grid;
            statusPill = status;
            powerButton = power;
            return root;
        }

        private ContextMenu BuildContextMenu()
        {
            ContextMenu menu = Theme.ContextMenu();
            menu.Items.Add(Theme.MenuItem("Task View", OpenTaskView));
            menu.Items.Add(Theme.MenuItem("Calendar", delegate { _manager.ToggleCalendar(this); }));
            menu.Items.Add(Theme.MenuItem("Quick settings", delegate { _manager.ToggleQuickSettings(this); }));
            menu.Items.Add(new Separator());

            MenuItem autostart = Theme.MenuItem("Start with Windows: Off", delegate { _manager.ToggleAutostart(); });
            menu.Items.Add(autostart);

            MenuItem hide = Theme.MenuItem("Hide bar", delegate { _manager.HideBarFromMenu(); });
            menu.Items.Add(hide);
            menu.Items.Add(new Separator());

            menu.Items.Add(Theme.MenuItem("Restart bar", delegate { _manager.Restart(); }));
            menu.Items.Add(Theme.MenuItem("Exit", delegate { _manager.Exit(); }));

            menu.Opened += delegate
            {
                autostart.Header = "Start with Windows: " + (StartupManager.IsEnabled ? "On" : "Off");
                hide.Header = _manager.BarsVisible ? "Hide bar" : "Show bar";
            };

            return menu;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _handle = new WindowInteropHelper(this).Handle;

            int exStyle = Native.GetWindowLong(_handle, Native.GWL_EXSTYLE);
            Native.SetWindowLong(_handle, Native.GWL_EXSTYLE,
                exStyle | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);

            HwndSource source = HwndSource.FromHwnd(_handle);
            if (source != null)
            {
                source.AddHook(WndProc);
            }

            _scale = Native.GetDpiForWindow(_handle) / 96.0;
            if (_scale <= 0)
            {
                _scale = 1.0;
            }
            _barPixels = (int)Math.Round(Theme.BarHeight * _scale);

            if (Native.EnableAcrylic(_handle, unchecked((int)0xE61E0D0D)))
            {
                _rootBorder.Background = Theme.BarAcrylicBrush;
            }
            else
            {
                _rootBorder.Background = Theme.BarSolidBrush;
            }
        }

        private void OnLoaded(object sender, EventArgs e)
        {
            EnsureAppBar();
            PositionBar();
        }

        private void OnDpiChanged(object sender, DpiChangedEventArgs e)
        {
            if (_handle == IntPtr.Zero)
            {
                return;
            }

            Dispatcher.BeginInvoke(new Action(delegate
            {
                _scale = Native.GetDpiForWindow(_handle) / 96.0;
                if (_scale <= 0)
                {
                    _scale = 1.0;
                }
                _barPixels = (int)Math.Round(Theme.BarHeight * _scale);

                if (_appBar != null)
                {
                    _appBar.Dispose();
                    _appBar = null;
                }

                EnsureAppBar();
                PositionBar();
            }));
        }

        private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message == Native.WM_APP + 1 && _appBar != null)
            {
                _appBar.SetPosition();
            }
            return IntPtr.Zero;
        }

        private void EnsureAppBar()
        {
            if (_handle == IntPtr.Zero)
            {
                return;
            }

            if (_appBar == null)
            {
                _appBar = new Native.AppBar(_handle, _screen, _barPixels);
            }

            _appBar.Height = _barPixels;
            _appBar.Register();
        }

        private void PositionBar()
        {
            if (_handle == IntPtr.Zero)
            {
                return;
            }

            uint flags = Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER;
            if (!_isHidden)
            {
                flags |= Native.SWP_SHOWWINDOW;
            }

            Native.SetWindowPos(_handle, Native.HWND_TOPMOST,
                _screen.Bounds.Left, _screen.Bounds.Top, _screen.Bounds.Width, _barPixels, flags);

            if (_appBar != null)
            {
                _appBar.Height = _barPixels;
                _appBar.SetPosition();
            }
        }

        public void SetFullscreenHidden(bool hidden)
        {
            if (_hiddenByFullscreen == hidden)
            {
                return;
            }

            _hiddenByFullscreen = hidden;
            UpdateVisibility();
        }

        public void SetUserHidden(bool hidden)
        {
            if (_hiddenByUser == hidden)
            {
                return;
            }

            _hiddenByUser = hidden;

            if (hidden)
            {
                if (_appBar != null)
                {
                    _appBar.Remove();
                }
            }
            else
            {
                EnsureAppBar();
            }

            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            bool hide = _hiddenByUser || _hiddenByFullscreen;
            if (hide == _isHidden)
            {
                return;
            }

            _isHidden = hide;

            if (hide)
            {
                if (_handle != IntPtr.Zero)
                {
                    Native.SetWindowPos(_handle, IntPtr.Zero, 0, 0, 0, 0,
                        Native.SWP_HIDEWINDOW | Native.SWP_NOMOVE | Native.SWP_NOSIZE |
                        Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);
                }
            }
            else
            {
                PositionBar();
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            _tick++;
            UpdateClock();

            if (_tick % 5 == 0)
            {
                UpdateNetwork();
            }

            if (_tick % 10 == 0)
            {
                UpdateBattery();
                UpdateVolume();
            }
        }

        private void UpdateClock()
        {
            string text = DateTime.Now.ToString("ddd MMM d  h:mm tt", CultureInfo.CurrentCulture);
            if (text != _lastClock)
            {
                _lastClock = text;
                _clockBlock.Text = text;
            }
        }

        private void UpdateBattery()
        {
            try
            {
                WinForms.PowerStatus status = WinForms.SystemInformation.PowerStatus;
                bool noBattery = (status.BatteryChargeStatus & WinForms.BatteryChargeStatus.NoSystemBattery) != 0;
                float percent = status.BatteryLifePercent;

                if (noBattery || percent < 0 || percent > 1)
                {
                    _batteryIcon.Text = "\uF1E6";
                    _batteryText.Text = "AC";
                    _batteryText.Foreground = Theme.MutedBrush;
                    return;
                }

                int value = (int)Math.Round(percent * 100.0);
                bool charging = (status.BatteryChargeStatus & WinForms.BatteryChargeStatus.Charging) != 0;

                if (charging)
                {
                    _batteryIcon.Text = "\uF0E7";
                }
                else if (value >= 90)
                {
                    _batteryIcon.Text = "\uF240";
                }
                else if (value >= 65)
                {
                    _batteryIcon.Text = "\uF241";
                }
                else if (value >= 40)
                {
                    _batteryIcon.Text = "\uF242";
                }
                else if (value >= 15)
                {
                    _batteryIcon.Text = "\uF243";
                }
                else
                {
                    _batteryIcon.Text = "\uF244";
                }

                _batteryText.Text = value.ToString(CultureInfo.InvariantCulture) + "%";
                _batteryText.Foreground = value <= 15 ? Theme.WarningBrush : Theme.MutedBrush;
                _batteryIcon.ToolTip = charging ? "Charging" : "Battery";
            }
            catch
            {
                _batteryIcon.Text = "\uF1E6";
                _batteryText.Text = "AC";
            }
        }

        private void UpdateNetwork()
        {
            bool available = false;
            try
            {
                available = NetworkInterface.GetIsNetworkAvailable();
            }
            catch
            {
            }

            _wifiIcon.Opacity = available ? 1.0 : 0.35;
            _wifiIcon.ToolTip = available ? "Wi-Fi: connected" : "Wi-Fi: offline";
        }

        private void UpdateVolume()
        {
            try
            {
                bool mute = Audio.GetMute();
                float volume = Audio.GetVolume();

                if (mute || volume < 0.01f)
                {
                    _volumeIcon.Text = "\uF026";
                }
                else if (volume < 0.5f)
                {
                    _volumeIcon.Text = "\uF027";
                }
                else
                {
                    _volumeIcon.Text = "\uF028";
                }

                _volumeIcon.ToolTip = mute ? "Muted" : "Volume";
            }
            catch
            {
            }
        }

        private static void OpenTaskView()
        {
            Native.SendWindowsKey(Native.VK_TAB);
        }

        public void DisposeWindow()
        {
            _timer.Stop();

            if (_appBar != null)
            {
                _appBar.Dispose();
                _appBar = null;
            }

            Close();
        }
    }
}

