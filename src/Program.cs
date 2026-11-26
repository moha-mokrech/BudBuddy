using System;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using BudBuddy.Models;
using BudBuddy.Services;
using BudBuddy.UI;
using WinForms = System.Windows.Forms;

namespace BudBuddy
{
    public class AppController : IDisposable
    {
        private readonly AppSettings _settings;
        private readonly ControlWindow _window;
        private readonly BleAirPodsWatcher _bleWatcher;
        private readonly WinForms.NotifyIcon _trayIcon;
        private readonly DispatcherTimer _refreshTimer;
        private readonly Dispatcher _dispatcher;

        private WinForms.ToolStripMenuItem _menuConnect;
        private WinForms.ToolStripMenuItem _menuAutoPopup;
        private WinForms.ToolStripMenuItem _menuStartup;
        private System.Drawing.Icon _currentTrayIcon;

        private PairedAirPodsDevice _paired;
        private AudioStateSnapshot _audio;
        private MediaSnapshot _media;
        private int _refreshInFlight;
        private bool _isBusyConnect;
        private bool _wasConnected;
        private bool _wasInEar;
        private string _lastTrayKey = "";
        private bool _disposed;

        public AppController(AppSettings settings, bool startMinimized)
        {
            _settings = settings;
            _dispatcher = Dispatcher.CurrentDispatcher;
            _window = new ControlWindow(_settings);

            WireWindowEvents();

            _trayIcon = new WinForms.NotifyIcon();
            _trayIcon.Text = "BudBuddy";
            _currentTrayIcon = TrayIconRenderer.CreateTrayIcon(null, false, false);
            _trayIcon.Icon = _currentTrayIcon;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += OnTrayMouseClick;
            _trayIcon.ContextMenuStrip = BuildTrayMenu();

            _bleWatcher = new BleAirPodsWatcher();
            _bleWatcher.TelemetryUpdated += OnBleTelemetryUpdated;
            try
            {
                _bleWatcher.Start();
            }
            catch
            {
            }

            _refreshTimer = new DispatcherTimer();
            _refreshTimer.Interval = TimeSpan.FromMilliseconds(1800);
            _refreshTimer.Tick += delegate { TriggerRefresh(); };
            _refreshTimer.Start();

            TriggerRefresh();

            if (!startMinimized)
            {
                _window.ShowFlyout(false);
            }
        }

        private void WireWindowEvents()
        {
            _window.ConnectDisconnectClicked += delegate { ToggleConnectDisconnect(); };

            _window.StereoModeClicked += delegate
            {
                var p = _paired;
                var a = _audio;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    AudioController.SetStereoMusicMode(p, a != null ? a.AlternateMicId : null);
                    Thread.Sleep(250);
                    TriggerRefresh();
                });
            };

            _window.CallModeClicked += delegate
            {
                var p = _paired;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    AudioController.SetCallHeadsetMode(p);
                    Thread.Sleep(250);
                    TriggerRefresh();
                });
            };

            _window.SpeakersModeClicked += delegate
            {
                var a = _audio;
                if (a == null || string.IsNullOrEmpty(a.AlternateOutputId)) return;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    AudioController.SetDefaultEndpoint(a.AlternateOutputId);
                    Thread.Sleep(200);
                    TriggerRefresh();
                });
            };

            _window.MuteToggled += delegate
            {
                var p = _paired;
                bool nextMute = _audio == null || !_audio.IsMuted;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    AudioController.SetMute(p, nextMute);
                    TriggerRefresh();
                });
            };

            _window.VolumeChanged += delegate(double val)
            {
                AudioController.SetMasterVolume(_paired, (float)val);
            };

            _window.BalanceChanged += delegate(double bal)
            {
                AudioController.SetBalance(_paired, (float)bal);
            };

            _window.PrevClicked += delegate
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaController.PreviousTrack(); Thread.Sleep(250); TriggerRefresh(); });
            };

            _window.PlayPauseClicked += delegate
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaController.PlayPause(); Thread.Sleep(250); TriggerRefresh(); });
            };

            _window.NextClicked += delegate
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaController.NextTrack(); Thread.Sleep(250); TriggerRefresh(); });
            };

            _window.SettingsChanged += delegate
            {
                if (_menuAutoPopup != null) _menuAutoPopup.Checked = _settings.AutoPopupOnCaseOpen;
            };

            _window.StartupToggled += delegate(bool enable)
            {
                string exe = Assembly.GetExecutingAssembly().Location;
                StartupManager.SetEnabled(enable, exe);
                if (_menuStartup != null) _menuStartup.Checked = StartupManager.IsEnabled();
                TriggerRefresh();
            };

            _window.OpenBluetoothSettingsClicked += delegate
            {
                StartupManager.OpenWindowsSettings("ms-settings:bluetooth");
            };

            _window.OpenSoundSettingsClicked += delegate
            {
                StartupManager.OpenWindowsSettings("ms-settings:sound");
            };

            _window.QuitClicked += delegate { ShutdownApp(); };
        }

        private WinForms.ContextMenuStrip BuildTrayMenu()
        {
            var menu = new WinForms.ContextMenuStrip();

            var openItem = new WinForms.ToolStripMenuItem("Open BudBuddy");
            openItem.Font = new System.Drawing.Font(openItem.Font, System.Drawing.FontStyle.Bold);
            openItem.Click += delegate { _window.ShowFlyout(false); };
            menu.Items.Add(openItem);

            _menuConnect = new WinForms.ToolStripMenuItem("Connect AirPods");
            _menuConnect.Click += delegate { ToggleConnectDisconnect(); };
            menu.Items.Add(_menuConnect);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            var stereoItem = new WinForms.ToolStripMenuItem("Stereo HQ Mode (PC Mic)");
            stereoItem.Click += delegate
            {
                var p = _paired;
                var a = _audio;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    AudioController.SetStereoMusicMode(p, a != null ? a.AlternateMicId : null);
                    TriggerRefresh();
                });
            };
            menu.Items.Add(stereoItem);

            var callItem = new WinForms.ToolStripMenuItem("Call Mode (AirPods Mic)");
            callItem.Click += delegate
            {
                var p = _paired;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    AudioController.SetCallHeadsetMode(p);
                    TriggerRefresh();
                });
            };
            menu.Items.Add(callItem);

            var playItem = new WinForms.ToolStripMenuItem("Play / Pause Media");
            playItem.Click += delegate
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaController.PlayPause(); TriggerRefresh(); });
            };
            menu.Items.Add(playItem);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            _menuAutoPopup = new WinForms.ToolStripMenuItem("Auto-Popup on Case Open");
            _menuAutoPopup.Checked = _settings.AutoPopupOnCaseOpen;
            _menuAutoPopup.CheckOnClick = true;
            _menuAutoPopup.Click += delegate
            {
                _settings.AutoPopupOnCaseOpen = _menuAutoPopup.Checked;
                _settings.Save();
                TriggerRefresh();
            };
            menu.Items.Add(_menuAutoPopup);

            _menuStartup = new WinForms.ToolStripMenuItem("Launch at Windows Startup");
            _menuStartup.Checked = StartupManager.IsEnabled();
            _menuStartup.CheckOnClick = true;
            _menuStartup.Click += delegate
            {
                string exe = Assembly.GetExecutingAssembly().Location;
                StartupManager.SetEnabled(_menuStartup.Checked, exe);
                _menuStartup.Checked = StartupManager.IsEnabled();
                TriggerRefresh();
            };
            menu.Items.Add(_menuStartup);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            var quitItem = new WinForms.ToolStripMenuItem("Quit");
            quitItem.Click += delegate { ShutdownApp(); };
            menu.Items.Add(quitItem);

            return menu;
        }

        private void OnTrayMouseClick(object sender, WinForms.MouseEventArgs e)
        {
            if (e.Button == WinForms.MouseButtons.Left)
            {
                if (_window.IsVisible)
                {
                    _window.Hide();
                }
                else
                {
                    TriggerRefresh();
                    _window.ShowFlyout(false);
                }
            }
        }

        private void ToggleConnectDisconnect()
        {
            if (_paired == null || _isBusyConnect) return;
            _isBusyConnect = true;
            bool targetDisconnect = _paired.IsBluetoothConnected;
            var targetDev = _paired;
            PushUi();

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (targetDisconnect)
                    {
                        AudioController.DisconnectAirPods(targetDev);
                    }
                    else
                    {
                        AudioController.ConnectAirPods(targetDev);
                    }
                    Thread.Sleep(1100);
                }
                finally
                {
                    _dispatcher.BeginInvoke(new Action(delegate
                    {
                        _isBusyConnect = false;
                        TriggerRefresh();
                    }));
                }
            });
        }

        private void OnBleTelemetryUpdated(AirPodsTelemetry telemetry, bool shouldPopup)
        {
            bool inEarNow = telemetry.LeftInEar || telemetry.RightInEar;
            if (_settings.AutoPauseWhenRemoved && _wasInEar && !inEarNow && _paired != null && _paired.IsBluetoothConnected)
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaController.PauseIfPlaying(); });
            }
            _wasInEar = inEarNow;

            _dispatcher.BeginInvoke(new Action(delegate
            {
                if (_disposed) return;
                PushUi();
                if (shouldPopup && _settings.AutoPopupOnCaseOpen)
                {
                    _window.ShowFlyout(true);
                }
            }));
        }

        private void TriggerRefresh()
        {
            if (_disposed) return;
            if (Interlocked.CompareExchange(ref _refreshInFlight, 1, 0) != 0) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var btList = BleAirPodsWatcher.FindPairedBluetoothDevices();
                    var paired = AudioController.DiscoverAirPods(btList);
                    if (paired != null && paired.ProductId != 0)
                    {
                        _bleWatcher.SetPreferredProductId(paired.ProductId);
                    }
                    var audio = AudioController.GetAudioSnapshot(paired);
                    var media = MediaController.GetSnapshot();

                    bool nowConnected = paired != null && paired.IsBluetoothConnected;
                    if (_settings.KeepStereoLockOnConnect && !_wasConnected && nowConnected &&
                        audio != null && !string.IsNullOrEmpty(audio.AlternateMicId))
                    {
                        AudioController.SetStereoMusicMode(paired, audio.AlternateMicId);
                        audio = AudioController.GetAudioSnapshot(paired);
                    }
                    else if (_settings.AutoPauseWhenRemoved && _wasConnected && !nowConnected)
                    {
                        MediaController.PauseIfPlaying();
                    }
                    _wasConnected = nowConnected;

                    _dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (_disposed) return;
                        _paired = paired;
                        _audio = audio;
                        _media = media;
                        PushUi();
                    }));
                }
                catch
                {
                }
                finally
                {
                    Interlocked.Exchange(ref _refreshInFlight, 0);
                }
            });
        }

        private void PushUi()
        {
            int? cachedCase;
            AirPodsTelemetry tel = _bleWatcher.GetLatest(_settings.TelemetryStaleSeconds, out cachedCase);
            bool startup = StartupManager.IsEnabled();

            _window.UpdateState(_paired, tel, cachedCase, _audio, _media, startup, _isBusyConnect);

            bool connected = _paired != null && _paired.IsBluetoothConnected;
            if (_menuConnect != null)
            {
                _menuConnect.Enabled = _paired != null && !_isBusyConnect;
                _menuConnect.Text = connected ? "Disconnect AirPods" : "Connect AirPods";
            }

            int? trayBat = null;
            bool trayCharging = false;
            if (tel != null)
            {
                if (tel.LeftBattery.HasValue && tel.RightBattery.HasValue)
                {
                    trayBat = Math.Min(tel.LeftBattery.Value, tel.RightBattery.Value);
                }
                else
                {
                    trayBat = tel.LeftBattery.HasValue ? tel.LeftBattery : tel.RightBattery;
                }
                trayCharging = tel.LeftCharging || tel.RightCharging;
            }

            string trayKey = string.Format("{0}|{1}|{2}", trayBat.HasValue ? trayBat.Value.ToString() : "-", connected, trayCharging);
            if (trayKey != _lastTrayKey)
            {
                _lastTrayKey = trayKey;
                var newIcon = TrayIconRenderer.CreateTrayIcon(trayBat, connected, trayCharging);
                var oldIcon = _currentTrayIcon;
                _currentTrayIcon = newIcon;
                _trayIcon.Icon = newIcon;
                if (oldIcon != null) oldIcon.Dispose();
            }

            string tipName = _paired != null && !string.IsNullOrEmpty(_paired.FriendlyName) ? _paired.FriendlyName : "BudBuddy";
            string tip;
            if (tel != null)
            {
                string l = tel.LeftBattery.HasValue ? tel.LeftBattery.Value + "%" : "--";
                string r = tel.RightBattery.HasValue ? tel.RightBattery.Value + "%" : "--";
                int? cVal = tel.CaseBattery.HasValue ? tel.CaseBattery : cachedCase;
                string c = cVal.HasValue ? cVal.Value + "%" : "--";
                tip = string.Format("{0}\nL: {1}  R: {2}  Case: {3}", tipName, l, r, c);
            }
            else
            {
                tip = string.Format("{0} ({1})", tipName, connected ? "Connected" : "Disconnected");
            }
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;
        }

        public void ShowFromExternalSignal()
        {
            _dispatcher.BeginInvoke(new Action(delegate
            {
                if (_disposed) return;
                TriggerRefresh();
                _window.ShowFlyout(false);
            }));
        }

        private void ShutdownApp()
        {
            Dispose();
            if (Application.Current != null)
            {
                Application.Current.Shutdown();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_refreshTimer != null) _refreshTimer.Stop();
            if (_bleWatcher != null) _bleWatcher.Dispose();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            if (_currentTrayIcon != null)
            {
                _currentTrayIcon.Dispose();
                _currentTrayIcon = null;
            }
            if (_window != null)
            {
                try { _window.Close(); } catch { }
            }
        }
    }

    public static class Program
    {
        private const string MutexName = @"Local\BudBuddy_SingleInstance_v1";
        private const string ShowEventName = @"Local\BudBuddy_ShowEvent_v1";

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (var ev = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch
                    {
                    }
                    return;
                }

                bool startMinimized = false;
                if (args != null)
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase))
                        {
                            startMinimized = true;
                        }
                    }
                }

                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                var settings = AppSettings.Load();
                using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (var controller = new AppController(settings, startMinimized))
                {
                    var signalStop = new ManualResetEvent(false);
                    var watcherThread = new Thread(delegate()
                    {
                        WaitHandle[] handles = new WaitHandle[] { showEvent, signalStop };
                        while (true)
                        {
                            int idx = WaitHandle.WaitAny(handles);
                            if (idx == 0)
                            {
                                controller.ShowFromExternalSignal();
                            }
                            else
                            {
                                break;
                            }
                        }
                    });
                    watcherThread.IsBackground = true;
                    watcherThread.Start();

                    app.Run();
                    signalStop.Set();
                }
            }
        }
    }
}
