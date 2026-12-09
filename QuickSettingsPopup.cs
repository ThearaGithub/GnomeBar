using System;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WinForms = System.Windows.Forms;

namespace GnomeBar
{
    internal sealed class QuickSettingsPopup : PopupWindow
    {
        private sealed class Tile
        {
            public Border Root;
            public TextBlock Icon;
            public TextBlock Title;
            public TextBlock Subtitle;

            public void SetActive(bool active)
            {
                Brush background = active ? Theme.AccentBrush : Theme.SurfaceHighBrush;
                Root.Background = background;
                Root.Tag = background;
                Brush foreground = active ? Theme.OnAccentBrush : Theme.TextBrush;
                Brush secondary = active
                    ? new SolidColorBrush(Color.FromArgb(0xB0, 0x11, 0x11, 0x1B))
                    : Theme.MutedBrush;

                Icon.Foreground = foreground;
                Title.Foreground = foreground;
                Subtitle.Foreground = secondary;
            }
        }

        private readonly BarManager _manager;
        private readonly Tile _wifiTile;
        private readonly Tile _bluetoothTile;
        private readonly Tile _nightTile;
        private readonly Tile _airplaneTile;
        private readonly VolumeSlider _volumeSlider;
        private readonly TextBlock _volumeText;
        private readonly Border _muteButton;
        private readonly TextBlock _muteIcon;
        private readonly TextBlock _batteryIcon;
        private readonly TextBlock _batteryTitle;
        private readonly TextBlock _batterySubtitle;
        private TextBlock _autostartText;
        private readonly FrameworkElement _powerButton;
        private WinForms.Screen _screen;

        public QuickSettingsPopup(BarManager manager)
            : base(340)
        {
            _manager = manager;

            StackPanel body = new StackPanel();

            UniformGrid tiles = new UniformGrid();
            tiles.Columns = 2;
            _wifiTile = MakeTile("\uF1EB", "Wi-Fi", "Offline",
                delegate { OpenSettings("ms-settings:network-wifi"); });
            _bluetoothTile = MakeTile("\uF293", "Bluetooth", "Settings",
                delegate { OpenSettings("ms-settings:bluetooth"); });
            _nightTile = MakeTile("\uF186", "Night light", "Settings",
                delegate { OpenSettings("ms-settings:nightlight"); });
            _airplaneTile = MakeTile("\uF072", "Airplane", "Settings",
                delegate { OpenSettings("ms-settings:network-airplanemode"); });
            _bluetoothTile.SetActive(false);
            _nightTile.SetActive(false);
            _airplaneTile.SetActive(false);
            tiles.Children.Add(_wifiTile.Root);
            tiles.Children.Add(_bluetoothTile.Root);
            tiles.Children.Add(_nightTile.Root);
            tiles.Children.Add(_airplaneTile.Root);
            body.Children.Add(tiles);

            Border volumeCard = new Border();
            volumeCard.Background = Theme.SurfaceHighBrush;
            volumeCard.CornerRadius = new CornerRadius(12);
            volumeCard.Padding = new Thickness(10, 8, 12, 8);
            volumeCard.Margin = new Thickness(3, 8, 3, 0);

            Grid volumeGrid = new Grid();
            volumeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            volumeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            volumeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _muteIcon = Theme.Icon("\uF028", 13, Theme.TextBrush);
            _muteButton = Theme.Clickable(_muteIcon, ToggleMute, new Thickness(6, 4, 6, 4), 6);
            _muteButton.ToolTip = "Mute";
            Grid.SetColumn(_muteButton, 0);
            volumeGrid.Children.Add(_muteButton);

            _volumeSlider = new VolumeSlider();
            _volumeSlider.Margin = new Thickness(8, 0, 8, 0);
            _volumeSlider.ValueChanged += delegate
            {
                Audio.SetVolume((float)_volumeSlider.Value);
                _volumeText.Text = Percent(_volumeSlider.Value);
            };
            Grid.SetColumn(_volumeSlider, 1);
            volumeGrid.Children.Add(_volumeSlider);

            _volumeText = Theme.TextBlock("0%", 11, FontWeights.Medium, Theme.MutedBrush);
            _volumeText.MinWidth = 30;
            _volumeText.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(_volumeText, 2);
            volumeGrid.Children.Add(_volumeText);

            volumeCard.Child = volumeGrid;
            body.Children.Add(volumeCard);

            Border batteryCard = new Border();
            batteryCard.Background = Theme.SurfaceHighBrush;
            batteryCard.CornerRadius = new CornerRadius(12);
            batteryCard.Padding = new Thickness(12, 9, 12, 9);
            batteryCard.Margin = new Thickness(3, 8, 3, 0);

            Grid batteryGrid = new Grid();
            batteryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            batteryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _batteryIcon = Theme.Icon("\uF240", 14, Theme.TextBrush);
            _batteryIcon.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(_batteryIcon, 0);
            batteryGrid.Children.Add(_batteryIcon);

            StackPanel batteryLabels = new StackPanel();
            _batteryTitle = Theme.TextBlock("Battery", 12, FontWeights.Medium, Theme.TextBrush);
            _batterySubtitle = Theme.TextBlock("", 10.5, FontWeights.Normal, Theme.MutedBrush);
            batteryLabels.Children.Add(_batteryTitle);
            batteryLabels.Children.Add(_batterySubtitle);
            Grid.SetColumn(batteryLabels, 1);
            batteryGrid.Children.Add(batteryLabels);

            batteryCard.Child = batteryGrid;
            body.Children.Add(batteryCard);

            Grid footer = new Grid();
            footer.Margin = new Thickness(3, 10, 3, 0);
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border autostart = Theme.Clickable(
                BuildAutostartContent(),
                ToggleAutostart,
                new Thickness(9, 5, 9, 5), 8);
            autostart.ToolTip = "Start GnomeBar with Windows";
            autostart.HorizontalAlignment = HorizontalAlignment.Left;
            Grid.SetColumn(autostart, 0);
            footer.Children.Add(autostart);

            Border settings = Theme.Clickable(
                Theme.Icon("\uF013", 13),
                delegate { OpenSettings("ms-settings:"); },
                new Thickness(8, 6, 8, 6), 8);
            settings.ToolTip = "Settings";
            Grid.SetColumn(settings, 1);
            footer.Children.Add(settings);

            Border power = Theme.Clickable(
                Theme.Icon("\uF011", 13),
                OpenPowerMenu,
                new Thickness(8, 6, 8, 6), 8);
            power.ToolTip = "Power";
            _powerButton = power;
            Grid.SetColumn(power, 2);
            footer.Children.Add(power);

            body.Children.Add(footer);
            SetBody(body);
            Refresh();
        }

        private Tile MakeTile(string glyph, string title, string subtitle, Action action)
        {
            Tile tile = new Tile();

            Grid content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            tile.Icon = Theme.Icon(glyph, 15, Theme.TextBrush);
            tile.Icon.HorizontalAlignment = HorizontalAlignment.Left;
            Grid.SetColumn(tile.Icon, 0);
            content.Children.Add(tile.Icon);

            StackPanel labels = new StackPanel();
            labels.VerticalAlignment = VerticalAlignment.Center;
            tile.Title = Theme.TextBlock(title, 11.5, FontWeights.SemiBold, Theme.TextBrush);
            tile.Subtitle = Theme.TextBlock(subtitle, 9.5, FontWeights.Normal, Theme.MutedBrush);
            labels.Children.Add(tile.Title);
            labels.Children.Add(tile.Subtitle);
            Grid.SetColumn(labels, 1);
            content.Children.Add(labels);

            Border root = Theme.Clickable(content, delegate
            {
                Dismiss();
                action();
            }, new Thickness(10, 8, 10, 8), 12);
            root.Height = 58;
            root.Margin = new Thickness(3);
            root.HorizontalAlignment = HorizontalAlignment.Stretch;
            root.VerticalAlignment = VerticalAlignment.Stretch;
            tile.Root = root;
            return tile;
        }

        private UIElement BuildAutostartContent()
        {
            StackPanel panel = new StackPanel();
            panel.Orientation = Orientation.Horizontal;

            TextBlock label = Theme.TextBlock("Start with Windows", 10.5, FontWeights.Medium, Theme.TextBrush);
            panel.Children.Add(label);

            _autostartText = Theme.TextBlock("Off", 10.5, FontWeights.SemiBold, Theme.AccentBrush);
            _autostartText.Margin = new Thickness(6, 0, 0, 0);
            panel.Children.Add(_autostartText);

            return panel;
        }

        private void ToggleAutostart()
        {
            StartupManager.SetEnabled(!StartupManager.IsEnabled);
            RefreshAutostart();
            _manager.NotifyAutostartChanged();
        }

        private void RefreshAutostart()
        {
            bool enabled = StartupManager.IsEnabled;
            _autostartText.Text = enabled ? "On" : "Off";
            _autostartText.Foreground = enabled ? Theme.AccentBrush : Theme.MutedBrush;
        }

        private void ToggleMute()
        {
            Audio.ToggleMute();
            RefreshVolume();
            _manager.NotifyVolumeChanged();
        }

        private void OpenPowerMenu()
        {
            Point point = _powerButton.PointToScreen(new Point(
                _powerButton.ActualWidth / 2, _powerButton.ActualHeight));
            Dismiss();
            _manager.ShowPowerMenuAt(point.X, point.Y + 2, _screen);
        }

        private static void OpenSettings(string uri)
        {
            Theme.OpenUri(uri);
        }

        private static string Percent(double value)
        {
            return ((int)Math.Round(value * 100.0)).ToString(CultureInfo.InvariantCulture) + "%";
        }

        protected override void OnShown()
        {
            Refresh();
        }

        public void SetScreen(WinForms.Screen screen)
        {
            _screen = screen;
        }

        private void Refresh()
        {
            RefreshNetwork();
            RefreshVolume();
            RefreshBattery();
            RefreshAutostart();
        }

        private void RefreshNetwork()
        {
            bool available = false;
            try
            {
                available = NetworkInterface.GetIsNetworkAvailable();
            }
            catch
            {
            }

            _wifiTile.Subtitle.Text = available ? "Connected" : "Offline";
            _wifiTile.SetActive(available);
        }

        private void RefreshVolume()
        {
            float volume = Audio.GetVolume();
            if (volume < 0f)
            {
                volume = 0f;
            }

            _volumeSlider.SetValueSilent(volume);
            _volumeText.Text = Percent(volume);

            bool mute = Audio.GetMute();
            if (mute)
            {
                _muteIcon.Text = "\uF026";
            }
            else if (volume < 0.01f)
            {
                _muteIcon.Text = "\uF026";
            }
            else if (volume < 0.5f)
            {
                _muteIcon.Text = "\uF027";
            }
            else
            {
                _muteIcon.Text = "\uF028";
            }
        }

        private void RefreshBattery()
        {
            try
            {
                WinForms.PowerStatus status = WinForms.SystemInformation.PowerStatus;
                bool noBattery = (status.BatteryChargeStatus & WinForms.BatteryChargeStatus.NoSystemBattery) != 0;
                float percent = status.BatteryLifePercent;

                if (noBattery || percent < 0 || percent > 1)
                {
                    _batteryIcon.Text = "\uF1E6";
                    _batteryTitle.Text = "AC power";
                    _batterySubtitle.Text = "No battery detected";
                    return;
                }

                int value = (int)Math.Round(percent * 100.0);
                bool charging = (status.BatteryChargeStatus & WinForms.BatteryChargeStatus.Charging) != 0;
                int seconds = status.BatteryLifeRemaining;

                _batteryTitle.Text = "Battery " + value.ToString(CultureInfo.InvariantCulture) + "%";

                string detail;
                if (charging)
                {
                    detail = "Charging";
                }
                else if (seconds > 0)
                {
                    detail = FormatRemaining(seconds);
                }
                else
                {
                    detail = "On battery";
                }

                _batterySubtitle.Text = detail;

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
            }
            catch
            {
                _batteryTitle.Text = "Battery";
                _batterySubtitle.Text = "Unavailable";
            }
        }

        private static string FormatRemaining(int seconds)
        {
            TimeSpan remaining = TimeSpan.FromSeconds(seconds);
            if (remaining.TotalHours >= 1)
            {
                return ((int)remaining.TotalHours).ToString(CultureInfo.InvariantCulture) + "h " +
                       remaining.Minutes.ToString(CultureInfo.InvariantCulture) + "m remaining";
            }
            return remaining.Minutes.ToString(CultureInfo.InvariantCulture) + "m remaining";
        }
    }
}

