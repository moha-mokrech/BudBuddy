using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace BudBuddy.Models
{
    public enum AirPodsModelKind
    {
        Unknown = 0,
        AirPods1,
        AirPods2,
        AirPods3,
        AirPods4,
        AirPods4Anc,
        AirPodsPro,
        AirPodsPro2,
        AirPodsMax,
        Beats
    }

    public class AirPodsModelInfo
    {
        public ushort ProductId { get; set; }
        public string DisplayName { get; set; }
        public AirPodsModelKind Kind { get; set; }
        public bool IsSingleUnit { get; set; }

        public AirPodsModelInfo(ushort pid, string name, AirPodsModelKind kind, bool singleUnit)
        {
            ProductId = pid;
            DisplayName = name;
            Kind = kind;
            IsSingleUnit = singleUnit;
        }
    }

    public static class AirPodsCatalog
    {
        private static readonly Dictionary<ushort, AirPodsModelInfo> ByPid = new Dictionary<ushort, AirPodsModelInfo>
        {
            { 0x2002, new AirPodsModelInfo(0x2002, "AirPods (1st Gen)", AirPodsModelKind.AirPods1, false) },
            { 0x200F, new AirPodsModelInfo(0x200F, "AirPods (2nd Gen)", AirPodsModelKind.AirPods2, false) },
            { 0x2013, new AirPodsModelInfo(0x2013, "AirPods (3rd Gen)", AirPodsModelKind.AirPods3, false) },
            { 0x2019, new AirPodsModelInfo(0x2019, "AirPods 4", AirPodsModelKind.AirPods4, false) },
            { 0x201B, new AirPodsModelInfo(0x201B, "AirPods 4 (ANC)", AirPodsModelKind.AirPods4Anc, false) },
            { 0x200E, new AirPodsModelInfo(0x200E, "AirPods Pro", AirPodsModelKind.AirPodsPro, false) },
            { 0x2014, new AirPodsModelInfo(0x2014, "AirPods Pro (2nd Gen)", AirPodsModelKind.AirPodsPro2, false) },
            { 0x2024, new AirPodsModelInfo(0x2024, "AirPods Pro 2 (USB-C)", AirPodsModelKind.AirPodsPro2, false) },
            { 0x2027, new AirPodsModelInfo(0x2027, "AirPods Pro (3rd Gen)", AirPodsModelKind.AirPodsPro2, false) },
            { 0x200A, new AirPodsModelInfo(0x200A, "AirPods Max", AirPodsModelKind.AirPodsMax, true) },
            { 0x201F, new AirPodsModelInfo(0x201F, "AirPods Max (USB-C)", AirPodsModelKind.AirPodsMax, true) },
            { 0x2003, new AirPodsModelInfo(0x2003, "Powerbeats3", AirPodsModelKind.Beats, true) },
            { 0x2005, new AirPodsModelInfo(0x2005, "BeatsX", AirPodsModelKind.Beats, true) },
            { 0x2006, new AirPodsModelInfo(0x2006, "Beats Solo3", AirPodsModelKind.Beats, true) },
            { 0x2009, new AirPodsModelInfo(0x2009, "Beats Studio3", AirPodsModelKind.Beats, true) },
            { 0x200B, new AirPodsModelInfo(0x200B, "Powerbeats Pro", AirPodsModelKind.Beats, false) },
            { 0x200C, new AirPodsModelInfo(0x200C, "Beats Solo Pro", AirPodsModelKind.Beats, true) },
            { 0x200D, new AirPodsModelInfo(0x200D, "Powerbeats", AirPodsModelKind.Beats, true) },
            { 0x2010, new AirPodsModelInfo(0x2010, "Beats Flex", AirPodsModelKind.Beats, true) },
            { 0x2011, new AirPodsModelInfo(0x2011, "Beats Studio Buds", AirPodsModelKind.Beats, false) },
            { 0x2012, new AirPodsModelInfo(0x2012, "Beats Fit Pro", AirPodsModelKind.Beats, false) },
            { 0x2016, new AirPodsModelInfo(0x2016, "Beats Studio Buds+", AirPodsModelKind.Beats, false) },
            { 0x2017, new AirPodsModelInfo(0x2017, "Beats Studio Pro", AirPodsModelKind.Beats, true) },
            { 0x2026, new AirPodsModelInfo(0x2026, "Beats Solo 4", AirPodsModelKind.Beats, true) }
        };

        public static AirPodsModelInfo Lookup(ushort productId)
        {
            AirPodsModelInfo info;
            if (ByPid.TryGetValue(productId, out info))
            {
                return info;
            }
            return new AirPodsModelInfo(productId, string.Format("Apple Audio (0x{0:X4})", productId), AirPodsModelKind.Unknown, false);
        }
    }

    public class AirPodsTelemetry
    {
        public ushort ProductId { get; set; }
        public string ModelName { get; set; }
        public AirPodsModelKind ModelKind { get; set; }
        public bool IsSingleUnit { get; set; }

        public int? LeftBattery { get; set; }
        public int? RightBattery { get; set; }
        public int? CaseBattery { get; set; }

        public bool LeftCharging { get; set; }
        public bool RightCharging { get; set; }
        public bool CaseCharging { get; set; }

        public bool LeftInEar { get; set; }
        public bool RightInEar { get; set; }
        public bool LidOpen { get; set; }
        public byte LidCounter { get; set; }
        public byte ColorCode { get; set; }
        public bool IsFlipped { get; set; }

        public short RssiDbm { get; set; }
        public ulong BleAddress { get; set; }
        public DateTime TimestampUtc { get; set; }
        public string RawHex { get; set; }
    }

    public class PairedAirPodsDevice
    {
        public string FriendlyName { get; set; }
        public ulong BluetoothAddress { get; set; }
        public ushort ProductId { get; set; }
        public bool IsBluetoothConnected { get; set; }
        public string A2dpEndpointId { get; set; }
        public string HfpRenderEndpointId { get; set; }
        public string HfpCaptureEndpointId { get; set; }
        public bool IsA2dpActive { get; set; }
        public bool IsHfpCaptureActive { get; set; }
    }

    public class AudioStateSnapshot
    {
        public bool HasAirPodsEndpoint { get; set; }
        public bool IsStereoActive { get; set; }
        public bool IsCallModeActive { get; set; }
        public bool IsDefaultOutputAirPods { get; set; }
        public bool IsDefaultMicAirPods { get; set; }
        public string ActiveOutputName { get; set; }
        public string ActiveInputName { get; set; }
        public string ActiveOutputId { get; set; }
        public double VolumePercent { get; set; }
        public double LeftChannelScalar { get; set; }
        public double RightChannelScalar { get; set; }
        public bool IsMuted { get; set; }
        public string AlternateOutputId { get; set; }
        public string AlternateOutputName { get; set; }
        public string AlternateMicId { get; set; }
        public string AlternateMicName { get; set; }
    }

    public class MediaSnapshot
    {
        public bool HasSession { get; set; }
        public bool IsPlaying { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string SourceApp { get; set; }
    }

    [DataContract]
    public class AppSettings
    {
        [DataMember] public bool AutoPopupOnCaseOpen { get; set; }
        [DataMember] public bool AutoPauseWhenRemoved { get; set; }
        [DataMember] public bool KeepStereoLockOnConnect { get; set; }
        [DataMember] public bool PinWindowOpen { get; set; }
        [DataMember] public int TelemetryStaleSeconds { get; set; }

        public AppSettings()
        {
            AutoPopupOnCaseOpen = true;
            AutoPauseWhenRemoved = false;
            KeepStereoLockOnConnect = true;
            PinWindowOpen = false;
            TelemetryStaleSeconds = 90;
        }

        public static string GetSettingsPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BudBuddy");
            return Path.Combine(dir, "settings.json");
        }

        public static AppSettings Load()
        {
            try
            {
                string path = GetSettingsPath();
                if (!File.Exists(path)) return new AppSettings();
                byte[] bytes = File.ReadAllBytes(path);
                using (var ms = new MemoryStream(bytes))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppSettings));
                    var loaded = ser.ReadObject(ms) as AppSettings;
                    if (loaded != null)
                    {
                        if (loaded.TelemetryStaleSeconds <= 0) loaded.TelemetryStaleSeconds = 90;
                        return loaded;
                    }
                }
            }
            catch
            {
            }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                string path = GetSettingsPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                var ser = new DataContractJsonSerializer(typeof(AppSettings));
                using (var ms = new MemoryStream())
                {
                    ser.WriteObject(ms, this);
                    File.WriteAllBytes(path, ms.ToArray());
                }
            }
            catch
            {
            }
        }
    }
}
