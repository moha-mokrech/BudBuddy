using System;
using System.Runtime.InteropServices;
using BudBuddy.Models;
using Windows.Media.Control;

namespace BudBuddy.Services
{
    public static class MediaController
    {
        private const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        private const byte VK_MEDIA_PREV_TRACK = 0xB1;
        private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private static GlobalSystemMediaTransportControlsSessionManager _manager;

        private static GlobalSystemMediaTransportControlsSessionManager GetManager()
        {
            if (_manager == null)
            {
                _manager = WinRtAwait.Run(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            }
            return _manager;
        }

        public static MediaSnapshot GetSnapshot()
        {
            var snap = new MediaSnapshot();
            try
            {
                var mgr = GetManager();
                if (mgr == null) return snap;
                var session = mgr.GetCurrentSession();
                if (session == null) return snap;

                snap.HasSession = true;
                var info = session.GetPlaybackInfo();
                if (info != null)
                {
                    snap.IsPlaying = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                }

                string app = session.SourceAppUserModelId ?? "";
                int bang = app.IndexOf('!');
                if (bang >= 0 && bang + 1 < app.Length) app = app.Substring(bang + 1);
                if (app.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    app = app.Substring(0, app.Length - 4);
                }
                snap.SourceApp = app;

                var props = WinRtAwait.Run(session.TryGetMediaPropertiesAsync());
                if (props != null)
                {
                    snap.Title = props.Title ?? "";
                    snap.Artist = props.Artist ?? "";
                }
            }
            catch
            {
            }
            return snap;
        }

        public static void PlayPause()
        {
            try
            {
                var mgr = GetManager();
                var session = mgr != null ? mgr.GetCurrentSession() : null;
                if (session != null)
                {
                    WinRtAwait.Run(session.TryTogglePlayPauseAsync());
                    return;
                }
            }
            catch
            {
            }
            SendMediaKey(VK_MEDIA_PLAY_PAUSE);
        }

        public static void PauseIfPlaying()
        {
            try
            {
                var mgr = GetManager();
                var session = mgr != null ? mgr.GetCurrentSession() : null;
                if (session == null) return;
                var info = session.GetPlaybackInfo();
                if (info != null && info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                {
                    WinRtAwait.Run(session.TryPauseAsync());
                }
            }
            catch
            {
            }
        }

        public static void NextTrack()
        {
            try
            {
                var mgr = GetManager();
                var session = mgr != null ? mgr.GetCurrentSession() : null;
                if (session != null)
                {
                    WinRtAwait.Run(session.TrySkipNextAsync());
                    return;
                }
            }
            catch
            {
            }
            SendMediaKey(VK_MEDIA_NEXT_TRACK);
        }

        public static void PreviousTrack()
        {
            try
            {
                var mgr = GetManager();
                var session = mgr != null ? mgr.GetCurrentSession() : null;
                if (session != null)
                {
                    WinRtAwait.Run(session.TrySkipPreviousAsync());
                    return;
                }
            }
            catch
            {
            }
            SendMediaKey(VK_MEDIA_PREV_TRACK);
        }

        private static void SendMediaKey(byte vk)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
    }
}
