using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GnomeBar
{
    internal sealed class TrayIcon : IDisposable
    {
        private sealed class DarkColorTable : ProfessionalColorTable
        {
            private static readonly Color MenuBackground = Color.FromArgb(30, 30, 46);
            private static readonly Color MenuHover = Color.FromArgb(49, 50, 68);
            private static readonly Color MenuBorderColor = Color.FromArgb(69, 71, 90);

            public override Color ToolStripDropDownBackground { get { return MenuBackground; } }
            public override Color ImageMarginGradientBegin { get { return MenuBackground; } }
            public override Color ImageMarginGradientMiddle { get { return MenuBackground; } }
            public override Color ImageMarginGradientEnd { get { return MenuBackground; } }
            public override Color MenuBorder { get { return MenuBorderColor; } }
            public override Color MenuItemBorder { get { return MenuHover; } }
            public override Color MenuItemSelected { get { return MenuHover; } }
            public override Color MenuItemSelectedGradientBegin { get { return MenuHover; } }
            public override Color MenuItemSelectedGradientEnd { get { return MenuHover; } }
            public override Color SeparatorDark { get { return MenuBorderColor; } }
            public override Color SeparatorLight { get { return MenuBackground; } }
            public override Color CheckBackground { get { return MenuHover; } }
            public override Color CheckSelectedBackground { get { return MenuHover; } }
            public override Color CheckPressedBackground { get { return MenuHover; } }
        }

        private readonly BarManager _manager;
        private readonly NotifyIcon _notify;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _showItem;
        private readonly ToolStripMenuItem _autostartItem;
        private readonly Icon _icon;

        public TrayIcon(BarManager manager)
        {
            _manager = manager;
            _icon = CreateIcon();

            _menu = new ContextMenuStrip();
            _menu.Renderer = new ToolStripProfessionalRenderer(new DarkColorTable());
            _menu.BackColor = Color.FromArgb(30, 30, 46);
            _menu.ForeColor = Color.FromArgb(205, 214, 244);
            _menu.ShowImageMargin = false;
            _menu.Font = new Font("Segoe UI", 9.5f);

            _showItem = new ToolStripMenuItem("Hide bar");
            _showItem.Click += delegate { _manager.ToggleBarsVisible(); };
            _menu.Items.Add(_showItem);

            ToolStripMenuItem quick = new ToolStripMenuItem("Quick settings");
            quick.Click += delegate { _manager.ShowQuickSettingsFromTray(); };
            _menu.Items.Add(quick);

            ToolStripMenuItem calendar = new ToolStripMenuItem("Calendar");
            calendar.Click += delegate { _manager.ShowCalendarFromTray(); };
            _menu.Items.Add(calendar);

            _menu.Items.Add(new ToolStripSeparator());

            _autostartItem = new ToolStripMenuItem("Start with Windows: Off");
            _autostartItem.Click += delegate { _manager.ToggleAutostart(); };
            _menu.Items.Add(_autostartItem);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem restart = new ToolStripMenuItem("Restart bar");
            restart.Click += delegate { _manager.Restart(); };
            _menu.Items.Add(restart);

            ToolStripMenuItem exit = new ToolStripMenuItem("Exit");
            exit.Click += delegate { _manager.Exit(); };
            _menu.Items.Add(exit);

            _menu.Opening += delegate { SyncMenu(); };

            _notify = new NotifyIcon();
            _notify.Icon = _icon;
            _notify.Text = "GnomeBar";
            _notify.ContextMenuStrip = _menu;
            _notify.Visible = true;
            _notify.DoubleClick += delegate { _manager.ToggleBarsVisible(); };
        }

        public void SyncMenu()
        {
            _showItem.Text = _manager.BarsVisible ? "Hide bar" : "Show bar";
            _autostartItem.Text = "Start with Windows: " + (StartupManager.IsEnabled ? "On" : "Off");
        }

        public void ShowHiddenNotice()
        {
            try
            {
                _notify.ShowBalloonTip(3000, "GnomeBar",
                    "GnomeBar is still running. Use this tray icon to show the bar again.",
                    ToolTipIcon.Info);
            }
            catch
            {
            }
        }

        private static Icon CreateIcon()
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.Clear(Color.Transparent);

                    using (GraphicsPath path = RoundedRect(new RectangleF(2, 2, 28, 28), 7))
                    using (SolidBrush background = new SolidBrush(Color.FromArgb(255, 13, 13, 30)))
                    using (Pen border = new Pen(Color.FromArgb(255, 205, 214, 244), 1.4f))
                    {
                        graphics.FillPath(background, path);
                        graphics.DrawPath(border, path);
                    }

                    using (SolidBrush light = new SolidBrush(Color.FromArgb(255, 205, 214, 244)))
                    {
                        graphics.FillRectangle(light, 7, 8, 18, 3);
                        graphics.FillEllipse(light, 7, 17, 4, 4);
                        graphics.FillEllipse(light, 14, 17, 4, 4);
                        graphics.FillEllipse(light, 21, 17, 4, 4);
                    }
                }

                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (Icon temporary = Icon.FromHandle(handle))
                    {
                        return (Icon)temporary.Clone();
                    }
                }
                finally
                {
                    Native.DestroyIcon(handle);
                }
            }
        }

        private static GraphicsPath RoundedRect(RectangleF rectangle, float radius)
        {
            float diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        public void Dispose()
        {
            try
            {
                _notify.Visible = false;
                _notify.Dispose();
            }
            catch
            {
            }

            try
            {
                _menu.Dispose();
            }
            catch
            {
            }

            try
            {
                _icon.Dispose();
            }
            catch
            {
            }
        }
    }
}
