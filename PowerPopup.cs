using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GnomeBar
{
    internal static class PowerActions
    {
        public static void Lock()
        {
            try
            {
                Native.LockWorkStation();
            }
            catch
            {
            }
        }

        public static void Sleep()
        {
            try
            {
                Native.SetSuspendState(false, false, false);
            }
            catch
            {
            }
        }

        public static void Restart()
        {
            RunShutdown("/r /t 0");
        }

        public static void ShutDown()
        {
            RunShutdown("/s /t 0");
        }

        private static void RunShutdown(string arguments)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo("shutdown.exe", arguments);
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                Program.Log(ex);
            }
        }
    }

    internal sealed class PowerPopup : PopupWindow
    {
        public PowerPopup()
            : base(190)
        {
            StackPanel body = new StackPanel();

            body.Children.Add(MakeAction("\uF023", "Lock", PowerActions.Lock));
            body.Children.Add(MakeAction("\uF186", "Sleep", PowerActions.Sleep));

            Border line = new Border();
            line.Height = 1;
            line.Background = Theme.DividerBrush;
            line.Margin = new Thickness(2, 6, 2, 6);
            body.Children.Add(line);

            body.Children.Add(MakeAction("\uF021", "Restart", PowerActions.Restart));
            body.Children.Add(MakeAction("\uF011", "Shut down", PowerActions.ShutDown));

            SetBody(body);
        }

        private Border MakeAction(string glyph, string label, Action action)
        {
            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock icon = Theme.Icon(glyph, 13, Theme.TextBrush);
            icon.HorizontalAlignment = HorizontalAlignment.Left;
            Grid.SetColumn(icon, 0);
            row.Children.Add(icon);

            TextBlock text = Theme.TextBlock(label, 12, FontWeights.Medium, Theme.TextBrush);
            Grid.SetColumn(text, 1);
            row.Children.Add(text);

            Border item = Theme.Clickable(row, delegate
            {
                Dismiss();
                action();
            }, new Thickness(8, 7, 8, 7), 7);
            item.HorizontalAlignment = HorizontalAlignment.Stretch;
            item.Margin = new Thickness(0, 1, 0, 1);
            return item;
        }
    }
}
