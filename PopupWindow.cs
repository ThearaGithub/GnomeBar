using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using WinForms = System.Windows.Forms;

namespace GnomeBar
{
    internal abstract class PopupWindow : Window
    {
        private readonly Border _border;

        public double ContentWidth { get; private set; }

        protected PopupWindow(double contentWidth)
        {
            ContentWidth = contentWidth;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ShowActivated = true;
            Width = contentWidth + Theme.PopupMargin * 2;
            SizeToContent = SizeToContent.Height;
            Opacity = 0;
            Left = -10000;
            Top = -10000;
            FontFamily = Theme.UiFont;
            Foreground = Theme.TextBrush;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            _border = new Border();
            _border.Margin = new Thickness(Theme.PopupMargin);
            _border.Padding = new Thickness(16);
            _border.CornerRadius = new CornerRadius(14);
            _border.Background = new SolidColorBrush(Color.FromArgb(0xF7, 0x1E, 0x1E, 0x2E));
            _border.BorderBrush = new SolidColorBrush(Color.FromArgb(0x2E, 0xCD, 0xD6, 0xF4));
            _border.BorderThickness = new Thickness(1);
            _border.Effect = new DropShadowEffect
            {
                BlurRadius = 24,
                ShadowDepth = 4,
                Opacity = 0.55,
                Color = Colors.Black
            };
            Content = _border;

            Deactivated += delegate { Dismiss(); };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    Dismiss();
                    e.Handled = true;
                }
            };
        }

        protected void SetBody(UIElement body)
        {
            _border.Child = body;
        }

        public bool IsOpen
        {
            get { return IsVisible; }
        }

        public void ToggleAt(double anchorX, double topY, WinForms.Screen screen)
        {
            if (IsVisible)
            {
                Dismiss();
            }
            else
            {
                ShowAt(anchorX, topY, screen);
            }
        }

        public void ShowAt(double anchorX, double topY, WinForms.Screen screen)
        {
            if (screen == null)
            {
                screen = WinForms.Screen.PrimaryScreen;
            }

            if (!IsVisible)
            {
                Opacity = 0;
                Show();
            }

            UpdateLayout();

            IntPtr handle = new WindowInteropHelper(this).Handle;
            double scale = Native.GetDpiForWindow(handle) / 96.0;
            if (scale <= 0)
            {
                scale = 1.0;
            }

            double windowWidth = ActualWidth * scale;
            double margin = Theme.PopupMargin * scale;
            double x = anchorX - windowWidth / 2;
            double minX = screen.WorkingArea.Left + 8 - margin;
            double maxX = screen.WorkingArea.Right - 8 + margin - windowWidth;
            if (x < minX)
            {
                x = minX;
            }
            if (x > maxX)
            {
                x = maxX;
            }

            double y = topY + 4 - margin;

            Native.SetWindowPos(handle, Native.HWND_TOPMOST,
                (int)Math.Round(x), (int)Math.Round(y), 0, 0,
                Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER | Native.SWP_SHOWWINDOW);

            Opacity = 1;
            Activate();
            OnShown();
        }

        protected virtual void OnShown()
        {
        }

        public void Dismiss()
        {
            if (IsVisible)
            {
                Hide();
            }
        }
    }
}
