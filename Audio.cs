using System;
using System.Runtime.InteropServices;

namespace GnomeBar
{
    internal static class Audio
    {
        private const int RenderEndpoint = 0;
        private const int MultimediaRole = 1;
        private const int ClsCtxAll = 23;

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator
        {
        }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
                [MarshalAs(UnmanagedType.IUnknown)] out object interfacePointer);
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr notify);
            int UnregisterControlChangeNotify(IntPtr notify);
            int GetChannelCount(out uint channelCount);
            int SetMasterVolumeLevel(float levelDb, IntPtr eventContext);
            int SetMasterVolumeLevelScalar(float level, IntPtr eventContext);
            int GetMasterVolumeLevel(out float levelDb);
            int GetMasterVolumeLevelScalar(out float level);
            int SetChannelVolumeLevel(uint channel, float levelDb, IntPtr eventContext);
            int SetChannelVolumeLevelScalar(uint channel, float level, IntPtr eventContext);
            int GetChannelVolumeLevel(uint channel, out float levelDb);
            int GetChannelVolumeLevelScalar(uint channel, out float level);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr eventContext);
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }

        public static float GetVolume()
        {
            IAudioEndpointVolume endpoint = null;
            try
            {
                endpoint = GetEndpoint();
                if (endpoint == null)
                {
                    return -1f;
                }

                float value;
                if (endpoint.GetMasterVolumeLevelScalar(out value) != 0)
                {
                    return -1f;
                }
                return value;
            }
            catch
            {
                return -1f;
            }
            finally
            {
                Release(endpoint);
            }
        }

        public static bool SetVolume(float level)
        {
            IAudioEndpointVolume endpoint = null;
            try
            {
                endpoint = GetEndpoint();
                if (endpoint == null)
                {
                    return false;
                }

                float clamped = Math.Max(0f, Math.Min(1f, level));
                return endpoint.SetMasterVolumeLevelScalar(clamped, IntPtr.Zero) == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                Release(endpoint);
            }
        }

        public static bool GetMute()
        {
            IAudioEndpointVolume endpoint = null;
            try
            {
                endpoint = GetEndpoint();
                if (endpoint == null)
                {
                    return false;
                }

                bool mute;
                if (endpoint.GetMute(out mute) != 0)
                {
                    return false;
                }
                return mute;
            }
            catch
            {
                return false;
            }
            finally
            {
                Release(endpoint);
            }
        }

        public static bool ToggleMute()
        {
            IAudioEndpointVolume endpoint = null;
            try
            {
                endpoint = GetEndpoint();
                if (endpoint == null)
                {
                    return false;
                }

                bool mute;
                if (endpoint.GetMute(out mute) != 0)
                {
                    return false;
                }
                return endpoint.SetMute(!mute, IntPtr.Zero) == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                Release(endpoint);
            }
        }

        private static IAudioEndpointVolume GetEndpoint()
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            try
            {
                enumerator = new MMDeviceEnumerator() as IMMDeviceEnumerator;
                if (enumerator == null)
                {
                    return null;
                }

                if (enumerator.GetDefaultAudioEndpoint(RenderEndpoint, MultimediaRole, out device) != 0 || device == null)
                {
                    return null;
                }

                Guid iid = typeof(IAudioEndpointVolume).GUID;
                object obj;
                if (device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out obj) != 0 || obj == null)
                {
                    return null;
                }

                return obj as IAudioEndpointVolume;
            }
            catch
            {
                return null;
            }
            finally
            {
                Release(device);
                Release(enumerator);
            }
        }

        private static void Release(object comObject)
        {
            if (comObject == null)
            {
                return;
            }

            try
            {
                Marshal.ReleaseComObject(comObject);
            }
            catch
            {
            }
        }
    }
}
