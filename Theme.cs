using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GnomeBar
{
    internal static class Theme
    {
        public const double BarHeight = 26.0;
        public const double PopupMargin = 16.0;

        public static readonly Color Background = Color.FromRgb(0x0D, 0x0D, 0x1E);
        public static readonly Color Surface = Color.FromRgb(0x1E, 0x1E, 0x2E);
        public static readonly Color SurfaceHigh = Color.FromRgb(0x31, 0x32, 0x44);
        public static readonly Color Text = Color.FromRgb(0xCD, 0xD6, 0xF4);
        public static readonly Color Muted = Color.FromRgb(0xA6, 0xAD, 0xC8);
        public static readonly Color Accent = Color.FromRgb(0x89, 0xB4, 0xFA);
        public static readonly Color OnAccent = Color.FromRgb(0x11, 0x11, 0x1B);
        public static readonly Color Warning = Color.FromRgb(0xF3, 0x8B, 0xA8);

        public static readonly Brush TextBrush = Freeze(new SolidColorBrush(Text));
        public static readonly Brush MutedBrush = Freeze(new SolidColorBrush(Muted));
        public static readonly Brush HoverBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x24, 0xCD, 0xD6, 0xF4)));
        public static readonly Brush DividerBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x30, 0xCD, 0xD6, 0xF4)));
        public static readonly Brush SurfaceBrush = Freeze(new SolidColorBrush(Surface));
        public static readonly Brush SurfaceHighBrush = Freeze(new SolidColorBrush(SurfaceHigh));
        public static readonly Brush AccentBrush = Freeze(new SolidColorBrush(Accent));
        public static readonly Brush OnAccentBrush = Freeze(new SolidColorBrush(OnAccent));
        public static readonly Brush WarningBrush = Freeze(new SolidColorBrush(Warning));
        public static readonly Brush TransparentBrush = Brushes.Transparent;
        public static readonly Brush BarSolidBrush = Freeze(new SolidColorBrush(Color.FromArgb(0xF2, 0x0D, 0x0D, 0x1E)));
        public static readonly Brush BarAcrylicBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x01, 0x0D, 0x0D, 0x1E)));

        public static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Display");
        public static readonly FontFamily IconFont = new FontFamily("JetBrainsMono NFP");
        public static readonly FontFamily FluentIcons = new FontFamily("Segoe Fluent Icons");

        private static Brush Freeze(Brush brush)
        {
            brush.Freeze();
            return brush;
        }

        public static TextBlock TextBlock(string text, double size, FontWeight weight, Brush brush)
        {
            TextBlock block = new TextBlock();
            block.Text = text;
            block.FontFamily = UiFont;
            block.FontSize = size;
            block.FontWeight = weight;
            block.Foreground = brush;
            block.VerticalAlignment = VerticalAlignment.Center;
            return block;
        }

        public static TextBlock Icon(string glyph, double size)
        {
            return Icon(glyph, size, TextBrush);
        }

        public static TextBlock Icon(string glyph, double size, Brush brush)
        {
            TextBlock block = new TextBlock();
            block.Text = glyph;
            block.FontFamily = IconFont;
            block.FontSize = size;
            block.Foreground = brush;
            block.VerticalAlignment = VerticalAlignment.Center;
            block.HorizontalAlignment = HorizontalAlignment.Center;
            return block;
        }

        public static TextBlock Fluent(string glyph, double size, Brush brush)
        {
            TextBlock block = new TextBlock();
            block.Text = glyph;
            block.FontFamily = FluentIcons;
            block.FontSize = size;
            block.Foreground = brush;
            block.VerticalAlignment = VerticalAlignment.Center;
            block.HorizontalAlignment = HorizontalAlignment.Center;
            return block;
        }

        public static Border Clickable(UIElement child, Action action)
        {
            return Clickable(child, action, new Thickness(8, 4, 8, 4), 6);
        }

        public static Border Clickable(UIElement child, Action action, Thickness padding, double radius)
        {
            Border border = new Border();
            border.Child = child;
            border.CornerRadius = new CornerRadius(radius);
            border.Padding = padding;
            border.Background = TransparentBrush;
            border.VerticalAlignment = VerticalAlignment.Center;
            border.Cursor = Cursors.Hand;

            border.MouseEnter += delegate { border.Background = HoverBrush; };
            border.MouseLeave += delegate
            {
                Brush baseBrush = border.Tag as Brush;
                border.Background = baseBrush != null ? baseBrush : TransparentBrush;
            };
            border.MouseLeftButtonUp += delegate
            {
                if (action != null)
                {
                    action();
                }
            };

            return border;
        }

        public static Border Divider()
        {
            Border divider = new Border();
            divider.Width = 1;
            divider.Height = 16;
            divider.Background = DividerBrush;
            divider.Margin = new Thickness(5, 0, 5, 0);
            divider.VerticalAlignment = VerticalAlignment.Center;
            return divider;
        }

        public static ContextMenu ContextMenu()
        {
            ContextMenu menu = new ContextMenu();
            menu.Background = SurfaceBrush;
            menu.Foreground = TextBrush;
            menu.BorderBrush = SurfaceHighBrush;
            menu.BorderThickness = new Thickness(1);
            menu.Padding = new Thickness(4);
            menu.FontFamily = UiFont;
            menu.FontSize = 12;
            menu.Resources[SystemColors.HighlightBrushKey] = HoverBrush;
            menu.Resources[SystemColors.HighlightTextBrushKey] = TextBrush;
            return menu;
        }

        public static MenuItem MenuItem(string header, Action action)
        {
            MenuItem item = new MenuItem();
            item.Header = header;
            item.Foreground = TextBrush;
            item.Background = Brushes.Transparent;
            item.Padding = new Thickness(12, 6, 12, 6);
            item.FontFamily = UiFont;
            item.FontSize = 12;
            if (action != null)
            {
                item.Click += delegate { action(); };
            }
            return item;
        }

        public static void OpenUri(string uri)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo(uri);
                info.UseShellExecute = true;
                System.Diagnostics.Process.Start(info);
            }
            catch
            {
            }
        }
    }
}
