using System;
using System.Collections.Generic;
using BudBuddy.Models;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace BudBuddy.Services
{
    public static class WinRtAwait
    {
        public static T Run<T>(IAsyncOperation<T> op)
        {
            if (op.Status == AsyncStatus.Started)
            {
                using (var ev = new System.Threading.ManualResetEventSlim(false))
                {
                    op.Completed = delegate { ev.Set(); };
                    ev.Wait();
                }
            }
            return op.GetResults();
        }
    }

    public static class AirPodsBleParser
    {
        public const ushort AppleCompanyId = 0x004C;

        public static int? DecodeBatteryNibble(int raw)
        {
            if (raw == 0xF) return null;
            if (raw < 0) return null;
            if (raw > 10) return null;
            return raw * 10;
        }

        public static AirPodsTelemetry TryParse(byte[] data, short rssi, ulong bleAddress, DateTime utcNow)
        {
            if (data == null || data.Length < 12) return null;
            if (data[0] != 0x07) return null;          // Apple Continuity: Proximity Pairing
            if (data[1] < 0x10) return null;           // Expected length >= 16 (typically 0x19 = 25)
            if (data[2] != 0x01) return null;          // Paired mode only (0x00 is pairing/setup)

            ushort pid = (ushort)((data[4] << 8) | data[3]);
            AirPodsModelInfo model = AirPodsCatalog.Lookup(pid);

            byte status = data[5];
            bool flip = (status & 0x20) == 0;

            int currBatRaw = data[6] & 0x0F;
            int anotBatRaw = (data[6] >> 4) & 0x0F;

            bool currInEar = (status & 0x02) != 0;
            bool anotInEar = (status & 0x08) != 0;

            int chgNibble = (data[7] >> 4) & 0x0F;
            bool currCharging = (chgNibble & 0x01) != 0;
            bool anotCharging = (chgNibble & 0x02) != 0;
            bool caseCharging = (chgNibble & 0x04) != 0;
            int caseRaw = data[7] & 0x0F;

            int? leftBat;
            int? rightBat;
            bool leftInEar;
            bool rightInEar;
            bool leftChg;
            bool rightChg;

            if (model.IsSingleUnit)
            {
                int? singleBat = DecodeBatteryNibble(currBatRaw);
                if (!singleBat.HasValue) singleBat = DecodeBatteryNibble(anotBatRaw);
                leftBat = singleBat;
                rightBat = singleBat;
                leftInEar = currInEar || anotInEar;
                rightInEar = leftInEar;
                leftChg = currCharging || anotCharging;
                rightChg = leftChg;
            }
            else if (flip)
            {
                leftBat = DecodeBatteryNibble(currBatRaw);
                rightBat = DecodeBatteryNibble(anotBatRaw);
                leftInEar = currInEar;
                rightInEar = anotInEar;
                leftChg = currCharging;
                rightChg = anotCharging;
            }
            else
            {
                leftBat = DecodeBatteryNibble(anotBatRaw);
                rightBat = DecodeBatteryNibble(currBatRaw);
                leftInEar = anotInEar;
                rightInEar = currInEar;
                leftChg = anotCharging;
                rightChg = currCharging;
            }

            int? caseBat = DecodeBatteryNibble(caseRaw);
            byte lidCounter = data[8];
            byte colorCode = data.Length > 9 ? data[9] : (byte)0;
            bool lidOpen = caseBat.HasValue;

            var t = new AirPodsTelemetry();
            t.ProductId = pid;
            t.ModelName = model.DisplayName;
            t.ModelKind = model.Kind;
            t.IsSingleUnit = model.IsSingleUnit;
            t.LeftBattery = leftBat;
            t.RightBattery = rightBat;
            t.CaseBattery = caseBat;
            t.LeftCharging = leftChg;
            t.RightCharging = rightChg;
            t.CaseCharging = caseCharging;
            t.LeftInEar = leftInEar;
            t.RightInEar = rightInEar;
            t.LidOpen = lidOpen;
            t.LidCounter = lidCounter;
            t.ColorCode = colorCode;
            t.IsFlipped = flip;
            t.RssiDbm = rssi;
            t.BleAddress = bleAddress;
            t.TimestampUtc = utcNow;
            t.RawHex = BitConverter.ToString(data).Replace("-", " ");
            return t;
        }
    }

    public class BleAirPodsWatcher : IDisposable
    {
        private BluetoothLEAdvertisementWatcher _watcher;
        private readonly object _lock = new object();
        private ushort _preferredPid;
        private AirPodsTelemetry _latest;
        private int? _lastKnownCaseBattery;
        private DateTime _lastKnownCaseUtc;
        private byte? _lastLidCounter;
        private bool _lastLidOpen;
        private bool _disposed;

        public event Action<AirPodsTelemetry, bool> TelemetryUpdated;

        public void SetPreferredProductId(ushort pid)
        {
            lock (_lock)
            {
                _preferredPid = pid;
            }
        }

        public void Start()
        {
            if (_watcher != null) return;
            _watcher = new BluetoothLEAdvertisementWatcher();
            _watcher.ScanningMode = BluetoothLEScanningMode.Active;

            var mfgFilter = new BluetoothLEManufacturerData();
            mfgFilter.CompanyId = AirPodsBleParser.AppleCompanyId;
            _watcher.AdvertisementFilter.Advertisement.ManufacturerData.Add(mfgFilter);

            _watcher.Received += OnAdvertisementReceived;
            _watcher.Start();
        }

        public AirPodsTelemetry GetLatest(int maxStaleSeconds, out int? cachedCaseBattery)
        {
            lock (_lock)
            {
                if ((DateTime.UtcNow - _lastKnownCaseUtc).TotalMinutes <= 15)
                {
                    cachedCaseBattery = _lastKnownCaseBattery;
                }
                else
                {
                    cachedCaseBattery = null;
                }

                if (_latest == null) return null;
                if ((DateTime.UtcNow - _latest.TimestampUtc).TotalSeconds > maxStaleSeconds)
                {
                    return null;
                }
                return _latest;
            }
        }

        private void OnAdvertisementReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
        {
            try
            {
                var mfgList = args.Advertisement.ManufacturerData;
                for (int i = 0; i < mfgList.Count; i++)
                {
                    var m = mfgList[i];
                    if (m.CompanyId != AirPodsBleParser.AppleCompanyId) continue;
                    var dr = DataReader.FromBuffer(m.Data);
                    byte[] bytes = new byte[m.Data.Length];
                    dr.ReadBytes(bytes);

                    AirPodsTelemetry parsed = AirPodsBleParser.TryParse(
                        bytes, args.RawSignalStrengthInDBm, args.BluetoothAddress, DateTime.UtcNow);
                    if (parsed == null) continue;

                    bool shouldPopup = false;
                    lock (_lock)
                    {
                        if (_preferredPid != 0 && parsed.ProductId != _preferredPid)
                        {
                            if (_latest != null && _latest.ProductId == _preferredPid &&
                                (DateTime.UtcNow - _latest.TimestampUtc).TotalSeconds < 30)
                            {
                                continue;
                            }
                            if (parsed.RssiDbm < -75) continue;
                        }

                        if (_latest != null && _latest.BleAddress != parsed.BleAddress &&
                            (DateTime.UtcNow - _latest.TimestampUtc).TotalSeconds < 6 &&
                            parsed.RssiDbm < _latest.RssiDbm - 8)
                        {
                            continue;
                        }

                        if (parsed.CaseBattery.HasValue)
                        {
                            _lastKnownCaseBattery = parsed.CaseBattery;
                            _lastKnownCaseUtc = parsed.TimestampUtc;
                        }

                        bool lidJustOpened = parsed.LidOpen && !_lastLidOpen;
                        bool counterChanged = _lastLidCounter.HasValue && _lastLidCounter.Value != parsed.LidCounter && parsed.LidOpen;
                        if (lidJustOpened || counterChanged)
                        {
                            shouldPopup = true;
                        }

                        _lastLidOpen = parsed.LidOpen;
                        _lastLidCounter = parsed.LidCounter;
                        _latest = parsed;
                    }

                    var handler = TelemetryUpdated;
                    if (handler != null)
                    {
                        handler(parsed, shouldPopup);
                    }
                }
            }
            catch
            {
            }
        }

        public static List<PairedAirPodsDevice> FindPairedBluetoothDevices()
        {
            var result = new List<PairedAirPodsDevice>();
            try
            {
                string sel = BluetoothDevice.GetDeviceSelectorFromPairingState(true);
                var list = WinRtAwait.Run(DeviceInformation.FindAllAsync(sel));
                for (int i = 0; i < list.Count; i++)
                {
                    var di = list[i];
                    try
                    {
                        var bth = WinRtAwait.Run(BluetoothDevice.FromIdAsync(di.Id));
                        if (bth == null) continue;
                        var item = new PairedAirPodsDevice();
                        item.FriendlyName = bth.Name;
                        item.BluetoothAddress = bth.BluetoothAddress;
                        item.IsBluetoothConnected = bth.ConnectionStatus == BluetoothConnectionStatus.Connected;
                        result.Add(item);
                        bth.Dispose();
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return result;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_watcher != null)
            {
                try
                {
                    _watcher.Received -= OnAdvertisementReceived;
                    _watcher.Stop();
                }
                catch
                {
                }
                _watcher = null;
            }
        }
    }
}
