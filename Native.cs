using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GnomeBar
{
    internal static class Native
    {
        public const int WM_APP = 0x8000;
        public const int ABN_POSCHANGED = 1;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const uint ABM_NEW = 0;
        public const uint ABM_REMOVE = 1;
        public const uint ABM_QUERYPOS = 2;
        public const uint ABM_SETPOS = 3;
        public const uint ABE_TOP = 1;

        public const uint MONITOR_DEFAULTTONEAREST = 2;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_HIDEWINDOW = 0x0080;
        public const uint SWP_NOOWNERZORDER = 0x0200;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        public const byte VK_LWIN = 0x5B;
        public const byte VK_TAB = 0x09;
        public const byte VK_X = 0x58;
        public const byte VK_VOLUME_MUTE = 0xAD;
        public const byte VK_VOLUME_DOWN = 0xAE;
        public const byte VK_VOLUME_UP = 0xAF;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("shell32.dll")]
        public static extern UIntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        public static void EnableDpiAwareness()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                if (SetProcessDpiAwareness(2) == 0)
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        public static extern bool LockWorkStation();

        [DllImport("powrprof.dll")]
        public static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public int GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        private const int WCA_ACCENT_POLICY = 19;
        private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;

        public static bool EnableAcrylic(IntPtr hwnd, int gradientColor)
        {
            AccentPolicy policy = new AccentPolicy();
            policy.AccentState = ACCENT_ENABLE_ACRYLICBLURBEHIND;
            policy.AccentFlags = 2;
            policy.GradientColor = gradientColor;
            policy.AnimationId = 0;

            int size = Marshal.SizeOf(typeof(AccentPolicy));
            IntPtr pointer = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(policy, pointer, false);
                WindowCompositionAttributeData data = new WindowCompositionAttributeData();
                data.Attribute = WCA_ACCENT_POLICY;
                data.Data = pointer;
                data.SizeOfData = size;
                return SetWindowCompositionAttribute(hwnd, ref data) != 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        public static void SendWindowsKey(byte key)
        {
            keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
            keybd_event(key, 0, 0, UIntPtr.Zero);
            keybd_event(key, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static void SendMediaKey(byte key)
        {
            keybd_event(key, 0, 0, UIntPtr.Zero);
            keybd_event(key, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static bool IsFullscreenOnScreen(Screen screen)
        {
            try
            {
                IntPtr handle = GetForegroundWindow();
                if (handle == IntPtr.Zero)
                {
                    return false;
                }

                uint processId;
                GetWindowThreadProcessId(handle, out processId);
                if (processId == (uint)Process.GetCurrentProcess().Id)
                {
                    return false;
                }

                StringBuilder className = new StringBuilder(256);
                GetClassName(handle, className, className.Capacity);
                string name = className.ToString();
                if (name == "Progman" || name == "WorkerW" || name == "Shell_TrayWnd" || name == "MultitaskingViewFrame")
                {
                    return false;
                }

                RECT windowRect;
                if (!GetWindowRect(handle, out windowRect))
                {
                    return false;
                }

                IntPtr monitor = MonitorFromWindow(handle, MONITOR_DEFAULTTONEAREST);
                MONITORINFO monitorInfo = new MONITORINFO();
                monitorInfo.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (!GetMonitorInfo(monitor, ref monitorInfo))
                {
                    return false;
                }

                RECT monitorRect = monitorInfo.rcMonitor;
                if (monitorRect.Left != screen.Bounds.Left || monitorRect.Top != screen.Bounds.Top ||
                    monitorRect.Right != screen.Bounds.Right || monitorRect.Bottom != screen.Bounds.Bottom)
                {
                    return false;
                }

                const int tolerance = 2;
                return windowRect.Left <= monitorRect.Left + tolerance &&
                       windowRect.Top <= monitorRect.Top + tolerance &&
                       windowRect.Right >= monitorRect.Right - tolerance &&
                       windowRect.Bottom >= monitorRect.Bottom - tolerance;
            }
            catch
            {
                return false;
            }
        }

        internal sealed class AppBar : IDisposable
        {
            private readonly IntPtr _window;
            private readonly Screen _screen;
            private int _height;
            private bool _registered;
            private bool _disposed;

            public AppBar(IntPtr window, Screen screen, int height)
            {
                _window = window;
                _screen = screen;
                _height = height;
            }

            public bool Registered
            {
                get { return _registered; }
            }

            public int Height
            {
                get { return _height; }
                set { _height = value; }
            }

            public void Register()
            {
                if (_registered || _disposed)
                {
                    return;
                }

                APPBARDATA data = CreateData();
                SHAppBarMessage(ABM_NEW, ref data);
                _registered = true;
                SetPosition();
            }

            public void SetPosition()
            {
                if (!_registered || _disposed)
                {
                    return;
                }

                APPBARDATA data = CreateData();
                data.uEdge = ABE_TOP;
                data.rc.Left = _screen.Bounds.Left;
                data.rc.Top = _screen.Bounds.Top;
                data.rc.Right = _screen.Bounds.Right;
                data.rc.Bottom = _screen.Bounds.Top + _height;

                SHAppBarMessage(ABM_QUERYPOS, ref data);
                data.rc.Bottom = data.rc.Top + _height;
                SHAppBarMessage(ABM_SETPOS, ref data);
            }

            public void Remove()
            {
                if (!_registered || _disposed)
                {
                    return;
                }

                APPBARDATA data = CreateData();
                SHAppBarMessage(ABM_REMOVE, ref data);
                _registered = false;
            }

            private APPBARDATA CreateData()
            {
                APPBARDATA data = new APPBARDATA();
                data.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
                data.hWnd = _window;
                data.uCallbackMessage = WM_APP + 1;
                return data;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                Remove();
                _disposed = true;
            }
        }
    }
}
