using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace GnomeBar
{
    internal static class Program
    {
        private static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GnomeBar", "error.log");

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "GnomeBar.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                try
                {
                    Native.EnableDpiAwareness();

                    Application app = new Application();
                    app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                    BarManager manager = null;

                    app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
                    {
                        Log(e.Exception);
                        e.Handled = true;
                    };

                    AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                    {
                        Log(e.ExceptionObject as Exception);
                    };

                    app.Startup += delegate
                    {
                        try
                        {
                            manager = new BarManager();
                            manager.Start();
                        }
                        catch (Exception ex)
                        {
                            Log(ex);
                            MessageBox.Show("GnomeBar could not start:\n\n" + ex.Message,
                                "GnomeBar", MessageBoxButton.OK, MessageBoxImage.Error);
                            app.Shutdown();
                        }
                    };

                    app.Exit += delegate
                    {
                        if (manager != null)
                        {
                            manager.Dispose();
                        }
                    };

                    app.Run();
                }
                catch (Exception ex)
                {
                    Log(ex);
                    MessageBox.Show("GnomeBar crashed while starting:\n\n" + ex.Message,
                        "GnomeBar", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public static void Log(Exception ex)
        {
            if (ex == null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}
