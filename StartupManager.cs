using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace GnomeBar
{
    internal static class StartupManager
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "GnomeBar";

        public static bool IsEnabled
        {
            get
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    {
                        return key != null && key.GetValue(ValueName) != null;
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        public static bool SetEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    if (enabled)
                    {
                        key.SetValue(ValueName, "\"" + ExecutablePath + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                return false;
            }
        }

        public static string ExecutablePath
        {
            get { return Process.GetCurrentProcess().MainModule.FileName; }
        }
    }
}
