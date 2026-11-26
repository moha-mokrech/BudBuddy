using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using BudBuddy.Models;

namespace BudBuddy.Services
{
    internal enum EDataFlow
    {
        eRender = 0,
        eCapture = 1,
        eAll = 2
    }

    internal enum ERole
    {
        eConsole = 0,
        eMultimedia = 1,
        eCommunications = 2
    }

    internal static class DeviceStateFlags
    {
        public const int Active = 0x00000001;
        public const int Disabled = 0x00000002;
        public const int NotPresent = 0x00000004;
        public const int Unplugged = 0x00000008;
        public const int All = 0x0000000F;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr pwszVal;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KSIDENTIFIER
    {
        public Guid Set;
        public uint Id;
        public uint Flags;
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr pClient);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr pClient);
    }

    [ComImport]
    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint pcDevices);
        [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        [PreserveSig] int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        [PreserveSig] int GetState(out int pdwState);
    }

    [ComImport]
    [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint cProps);
        [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr pNotify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr pNotify);
        [PreserveSig] int GetChannelCount(out uint pnChannelCount);
        [PreserveSig] int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float pfLevelDB);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
        [PreserveSig] int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
    }

    [ComImport]
    [Guid("2A07407E-6497-4A18-9787-32F79BD0D98F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDeviceTopology
    {
        [PreserveSig] int GetConnectorCount(out uint pCount);
        [PreserveSig] int GetConnector(uint nIndex, out IConnector ppConnector);
        [PreserveSig] int GetSubunitCount(out uint pCount);
        [PreserveSig] int GetSubunit(uint nIndex, [MarshalAs(UnmanagedType.IUnknown)] out object ppSubunit);
        [PreserveSig] int GetPartById(uint nId, [MarshalAs(UnmanagedType.IUnknown)] out object ppPart);
        [PreserveSig] int GetDeviceId([MarshalAs(UnmanagedType.LPWStr)] out string ppwstrDeviceId);
        [PreserveSig] int GetSignalPath([MarshalAs(UnmanagedType.IUnknown)] object pIPartFrom, [MarshalAs(UnmanagedType.IUnknown)] object pIPartTo, [MarshalAs(UnmanagedType.Bool)] bool bRejectMixedPaths, [MarshalAs(UnmanagedType.IUnknown)] out object ppParts);
    }

    [ComImport]
    [Guid("9c2c4058-23f5-41de-877a-df3af236a09e")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IConnector
    {
        [PreserveSig] int GetType(out int pType);
        [PreserveSig] int GetDataFlow(out int pFlow);
        [PreserveSig] int ConnectTo(IConnector pConnectTo);
        [PreserveSig] int Disconnect();
        [PreserveSig] int IsConnected([MarshalAs(UnmanagedType.Bool)] out bool pbConnected);
        [PreserveSig] int GetConnectedTo(out IConnector ppConTo);
        [PreserveSig] int GetConnectorIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string ppwstrConnectorId);
        [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string ppwstrDeviceId);
    }

    [ComImport]
    [Guid("28F54685-06FD-11D2-B27A-00A0C9223196")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IKsControl
    {
        [PreserveSig] int KsProperty(IntPtr pProperty, uint cbPropertyLength, IntPtr pPropertyData, uint cbDataLength, out uint pcbBytesReturned);
        [PreserveSig] int KsMethod(IntPtr pMethod, uint cbMethodLength, IntPtr pMethodData, uint cbDataLength, out uint pcbBytesReturned);
        [PreserveSig] int KsEvent(IntPtr pEvent, uint cbEventLength, IntPtr pEventData, uint cbDataLength, out uint pcbBytesReturned);
    }

    [ComImport]
    [Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr ppFormat);
        [PreserveSig] int GetDeviceFormat([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [In, MarshalAs(UnmanagedType.Bool)] bool bDefault, IntPtr ppFormat);
        [PreserveSig] int ResetDeviceFormat([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName);
        [PreserveSig] int SetDeviceFormat([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr ppEndpointFormat, IntPtr ppMixFormat);
        [PreserveSig] int GetProcessingPeriod([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [In, MarshalAs(UnmanagedType.Bool)] bool bDefault, IntPtr pmnsDuration, IntPtr pmnsPeriod);
        [PreserveSig] int SetProcessingPeriod([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pmnsDuration);
        [PreserveSig] int GetShareMode([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pMode);
        [PreserveSig] int SetShareMode([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pMode);
        [PreserveSig] int GetPropertyValue([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pKey, IntPtr pvValue);
        [PreserveSig] int SetPropertyValue([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pKey, IntPtr pvValue);
        [PreserveSig] int SetDefaultEndpoint([In, MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, [In, MarshalAs(UnmanagedType.U4)] ERole role);
        [PreserveSig] int SetEndpointVisibility([In, MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [In, MarshalAs(UnmanagedType.Bool)] bool bVisible);
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorCom { }

    [ComImport]
    [Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    internal class CPolicyConfigClient { }

    public class AudioEndpointInfo
    {
        public string Id { get; set; }
        public string FriendlyName { get; set; }
        public int State { get; set; }
        public bool IsCapture { get; set; }
        public string TopologyPath { get; set; }
        public bool IsAppleBluetooth { get; set; }
        public bool IsA2dp { get; set; }
        public bool IsHfp { get; set; }
        public ushort ProductId { get; set; }
        public ulong BluetoothAddress { get; set; }
    }

    public static class AudioController
    {
        private static readonly Guid KSPROPSETID_BtAudio = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D");
        private const uint KSPROPERTY_ONESHOT_RECONNECT = 0;
        private const uint KSPROPERTY_ONESHOT_DISCONNECT = 1;
        private const uint KSPROPERTY_TYPE_GET = 1;
        private const int CLSCTX_ALL = 23;

        private static readonly Regex PidRegex = new Regex(@"pid&([0-9a-fA-F]{4})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex VidRegex = new Regex(@"vid&(?:0001)?([0-9a-fA-F]{4})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex MacRegex = new Regex(@"#([0-9a-fA-F]{12})_", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        private static string GetFriendlyName(IMMDevice dev)
        {
            IPropertyStore store = null;
            try
            {
                if (dev.OpenPropertyStore(0, out store) != 0 || store == null) return "Audio Device";
                var key = new PROPERTYKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };
                PROPVARIANT pv;
                if (store.GetValue(ref key, out pv) == 0)
                {
                    try
                    {
                        if (pv.vt == 31 && pv.pwszVal != IntPtr.Zero)
                        {
                            return Marshal.PtrToStringUni(pv.pwszVal) ?? "Audio Device";
                        }
                    }
                    finally
                    {
                        PropVariantClear(ref pv);
                    }
                }
            }
            catch
            {
            }
            return "Audio Device";
        }

        private static string GetConnectedTopologyPath(IMMDevice dev)
        {
            try
            {
                Guid iidTopo = typeof(IDeviceTopology).GUID;
                object topoObj;
                if (dev.Activate(ref iidTopo, CLSCTX_ALL, IntPtr.Zero, out topoObj) != 0 || topoObj == null) return "";
                var topo = (IDeviceTopology)topoObj;
                uint cnt;
                if (topo.GetConnectorCount(out cnt) != 0 || cnt == 0) return "";
                IConnector conn;
                if (topo.GetConnector(0, out conn) != 0 || conn == null) return "";
                string devId;
                if (conn.GetDeviceIdConnectedTo(out devId) == 0 && !string.IsNullOrEmpty(devId))
                {
                    return devId;
                }
            }
            catch
            {
            }
            return "";
        }

        public static List<AudioEndpointInfo> EnumerateEndpoints(bool capture)
        {
            var list = new List<AudioEndpointInfo>();
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                IMMDeviceCollection col;
                int hr = en.EnumAudioEndpoints(capture ? (int)EDataFlow.eCapture : (int)EDataFlow.eRender, DeviceStateFlags.All, out col);
                if (hr != 0 || col == null) return list;

                uint count;
                col.GetCount(out count);
                for (uint i = 0; i < count; i++)
                {
                    IMMDevice d;
                    if (col.Item(i, out d) != 0 || d == null) continue;
                    string id;
                    d.GetId(out id);
                    int st;
                    d.GetState(out st);
                    string name = GetFriendlyName(d);
                    string topoPath = GetConnectedTopologyPath(d);
                    string lowerTopo = (topoPath ?? "").ToLowerInvariant();
                    string lowerName = (name ?? "").ToLowerInvariant();

                    var info = new AudioEndpointInfo();
                    info.Id = id;
                    info.FriendlyName = name;
                    info.State = st;
                    info.IsCapture = capture;
                    info.TopologyPath = topoPath;

                    Match vm = VidRegex.Match(lowerTopo);
                    bool isAppleVid = vm.Success && vm.Groups[1].Value.Equals("004c", StringComparison.OrdinalIgnoreCase);
                    info.IsA2dp = lowerTopo.Contains("0000110b-") || (lowerTopo.Contains("bthenum") && !lowerName.Contains("hands-free") && !capture);
                    info.IsHfp = lowerTopo.Contains("bthhfenum") || lowerTopo.Contains("0000111e-") || lowerName.Contains("hands-free");
                    info.IsAppleBluetooth = isAppleVid || ((info.IsA2dp || info.IsHfp) && lowerName.Contains("airpods"));

                    Match pm = PidRegex.Match(lowerTopo);
                    ushort pidVal;
                    if (pm.Success && ushort.TryParse(pm.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out pidVal))
                    {
                        info.ProductId = pidVal;
                    }

                    Match mm = MacRegex.Match(lowerTopo);
                    ulong macVal;
                    if (mm.Success && ulong.TryParse(mm.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out macVal))
                    {
                        info.BluetoothAddress = macVal;
                    }

                    list.Add(info);
                }
            }
            catch
            {
            }
            return list;
        }

        public static PairedAirPodsDevice DiscoverAirPods(List<PairedAirPodsDevice> pairedBt)
        {
            var render = EnumerateEndpoints(false);
            var capture = EnumerateEndpoints(true);

            PairedAirPodsDevice best = null;
            if (pairedBt != null)
            {
                for (int i = 0; i < pairedBt.Count; i++)
                {
                    var bt = pairedBt[i];
                    string macHex = bt.BluetoothAddress.ToString("x12");
                    bool nameMatch = !string.IsNullOrEmpty(bt.FriendlyName) &&
                                     bt.FriendlyName.IndexOf("AirPods", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool endpointMatch = false;
                    ushort foundPid = 0;

                    for (int r = 0; r < render.Count; r++)
                    {
                        var ep = render[r];
                        if ((ep.BluetoothAddress == bt.BluetoothAddress && ep.BluetoothAddress != 0) ||
                            (!string.IsNullOrEmpty(ep.TopologyPath) && ep.TopologyPath.IndexOf(macHex, StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            if (ep.IsAppleBluetooth) endpointMatch = true;
                            if (ep.ProductId != 0) foundPid = ep.ProductId;
                        }
                    }

                    if (!nameMatch && !endpointMatch) continue;

                    best = new PairedAirPodsDevice();
                    best.FriendlyName = bt.FriendlyName;
                    best.BluetoothAddress = bt.BluetoothAddress;
                    best.IsBluetoothConnected = bt.IsBluetoothConnected;
                    best.ProductId = foundPid != 0 ? foundPid : (ushort)0x200E;
                    break;
                }
            }

            if (best == null)
            {
                for (int r = 0; r < render.Count; r++)
                {
                    var ep = render[r];
                    if (ep.IsAppleBluetooth && ep.IsA2dp)
                    {
                        best = new PairedAirPodsDevice();
                        best.FriendlyName = ep.FriendlyName.Replace("Headphones (", "").TrimEnd(')');
                        best.BluetoothAddress = ep.BluetoothAddress;
                        best.ProductId = ep.ProductId != 0 ? ep.ProductId : (ushort)0x200E;
                        best.IsBluetoothConnected = ep.State == DeviceStateFlags.Active;
                        break;
                    }
                }
            }

            if (best == null) return null;

            string targetMac = best.BluetoothAddress != 0 ? best.BluetoothAddress.ToString("x12") : "";
            for (int r = 0; r < render.Count; r++)
            {
                var ep = render[r];
                bool matches = (targetMac.Length == 12 && ep.TopologyPath.IndexOf(targetMac, StringComparison.OrdinalIgnoreCase) >= 0) ||
                               ep.IsAppleBluetooth ||
                               ep.FriendlyName.IndexOf(best.FriendlyName, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!matches) continue;

                if (ep.IsA2dp && string.IsNullOrEmpty(best.A2dpEndpointId))
                {
                    best.A2dpEndpointId = ep.Id;
                    best.IsA2dpActive = ep.State == DeviceStateFlags.Active;
                }
                else if (ep.IsHfp && string.IsNullOrEmpty(best.HfpRenderEndpointId))
                {
                    best.HfpRenderEndpointId = ep.Id;
                }
            }

            for (int c = 0; c < capture.Count; c++)
            {
                var ep = capture[c];
                bool matches = (targetMac.Length == 12 && ep.TopologyPath.IndexOf(targetMac, StringComparison.OrdinalIgnoreCase) >= 0) ||
                               ep.IsAppleBluetooth ||
                               ep.FriendlyName.IndexOf(best.FriendlyName, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!matches) continue;

                if (string.IsNullOrEmpty(best.HfpCaptureEndpointId))
                {
                    best.HfpCaptureEndpointId = ep.Id;
                    best.IsHfpCaptureActive = ep.State == DeviceStateFlags.Active;
                }
            }

            if (best.IsA2dpActive || best.IsHfpCaptureActive)
            {
                best.IsBluetoothConnected = true;
            }
            return best;
        }

        public static AudioStateSnapshot GetAudioSnapshot(PairedAirPodsDevice airpods)
        {
            var snap = new AudioStateSnapshot();
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                string defRenderId = "";
                string defRenderName = "";
                string defCaptureId = "";
                string defCaptureName = "";

                IMMDevice defRenderDev = null;
                if (en.GetDefaultAudioEndpoint((int)EDataFlow.eRender, (int)ERole.eMultimedia, out defRenderDev) == 0 && defRenderDev != null)
                {
                    defRenderDev.GetId(out defRenderId);
                    defRenderName = GetFriendlyName(defRenderDev);
                }

                IMMDevice defCaptureDev = null;
                if (en.GetDefaultAudioEndpoint((int)EDataFlow.eCapture, (int)ERole.eCommunications, out defCaptureDev) == 0 && defCaptureDev != null)
                {
                    defCaptureDev.GetId(out defCaptureId);
                    defCaptureName = GetFriendlyName(defCaptureDev);
                }

                snap.ActiveOutputId = defRenderId;
                snap.ActiveOutputName = defRenderName;
                snap.ActiveInputName = defCaptureName;

                if (airpods != null)
                {
                    snap.HasAirPodsEndpoint = !string.IsNullOrEmpty(airpods.A2dpEndpointId) || !string.IsNullOrEmpty(airpods.HfpRenderEndpointId);
                    snap.IsDefaultOutputAirPods =
                        (!string.IsNullOrEmpty(airpods.A2dpEndpointId) && defRenderId == airpods.A2dpEndpointId) ||
                        (!string.IsNullOrEmpty(airpods.HfpRenderEndpointId) && defRenderId == airpods.HfpRenderEndpointId);
                    snap.IsDefaultMicAirPods = !string.IsNullOrEmpty(airpods.HfpCaptureEndpointId) && defCaptureId == airpods.HfpCaptureEndpointId;
                    snap.IsStereoActive = airpods.IsA2dpActive && !snap.IsDefaultMicAirPods;
                    snap.IsCallModeActive = snap.IsDefaultMicAirPods || (!string.IsNullOrEmpty(airpods.HfpRenderEndpointId) && defRenderId == airpods.HfpRenderEndpointId);
                }

                var renders = EnumerateEndpoints(false);
                for (int i = 0; i < renders.Count; i++)
                {
                    var ep = renders[i];
                    if (ep.State == DeviceStateFlags.Active && !ep.IsAppleBluetooth && !ep.IsA2dp && !ep.IsHfp)
                    {
                        snap.AlternateOutputId = ep.Id;
                        snap.AlternateOutputName = ep.FriendlyName;
                        break;
                    }
                }

                var captures = EnumerateEndpoints(true);
                for (int i = 0; i < captures.Count; i++)
                {
                    var ep = captures[i];
                    if (ep.State == DeviceStateFlags.Active && !ep.IsAppleBluetooth && !ep.IsHfp)
                    {
                        snap.AlternateMicId = ep.Id;
                        snap.AlternateMicName = ep.FriendlyName;
                        break;
                    }
                }

                IMMDevice volTarget = null;
                if (airpods != null && airpods.IsA2dpActive && !string.IsNullOrEmpty(airpods.A2dpEndpointId))
                {
                    en.GetDevice(airpods.A2dpEndpointId, out volTarget);
                }
                if (volTarget == null) volTarget = defRenderDev;

                if (volTarget != null)
                {
                    Guid iidVol = typeof(IAudioEndpointVolume).GUID;
                    object volObj;
                    if (volTarget.Activate(ref iidVol, CLSCTX_ALL, IntPtr.Zero, out volObj) == 0 && volObj != null)
                    {
                        var vol = (IAudioEndpointVolume)volObj;
                        float master;
                        vol.GetMasterVolumeLevelScalar(out master);
                        bool muted;
                        vol.GetMute(out muted);
                        uint ch;
                        vol.GetChannelCount(out ch);
                        float leftCh = master;
                        float rightCh = master;
                        if (ch >= 2)
                        {
                            vol.GetChannelVolumeLevelScalar(0, out leftCh);
                            vol.GetChannelVolumeLevelScalar(1, out rightCh);
                        }
                        snap.VolumePercent = Math.Round(master * 100.0);
                        snap.LeftChannelScalar = leftCh;
                        snap.RightChannelScalar = rightCh;
                        snap.IsMuted = muted;
                    }
                }
            }
            catch
            {
            }
            return snap;
        }

        private static bool SendBtKsOneShot(string endpointId, bool connect)
        {
            if (string.IsNullOrEmpty(endpointId)) return false;
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                IMMDevice dev;
                if (en.GetDevice(endpointId, out dev) != 0 || dev == null) return false;

                string ksDeviceId = GetConnectedTopologyPath(dev);
                if (string.IsNullOrEmpty(ksDeviceId)) return false;

                IMMDevice ksDev;
                if (en.GetDevice(ksDeviceId, out ksDev) != 0 || ksDev == null) return false;

                Guid iidKs = typeof(IKsControl).GUID;
                object ksObj;
                if (ksDev.Activate(ref iidKs, CLSCTX_ALL, IntPtr.Zero, out ksObj) != 0 || ksObj == null) return false;

                var ks = (IKsControl)ksObj;
                var prop = new KSIDENTIFIER
                {
                    Set = KSPROPSETID_BtAudio,
                    Id = connect ? KSPROPERTY_ONESHOT_RECONNECT : KSPROPERTY_ONESHOT_DISCONNECT,
                    Flags = KSPROPERTY_TYPE_GET
                };
                int size = Marshal.SizeOf(typeof(KSIDENTIFIER));
                IntPtr pProp = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(prop, pProp, false);
                    uint ret;
                    int hr = ks.KsProperty(pProp, (uint)size, IntPtr.Zero, 0, out ret);
                    return hr == 0;
                }
                finally
                {
                    Marshal.FreeHGlobal(pProp);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool ConnectAirPods(PairedAirPodsDevice airpods)
        {
            if (airpods == null) return false;
            bool ok = SendBtKsOneShot(airpods.A2dpEndpointId, true);
            if (!ok && !string.IsNullOrEmpty(airpods.HfpCaptureEndpointId))
            {
                ok = SendBtKsOneShot(airpods.HfpCaptureEndpointId, true);
            }
            return ok;
        }

        public static bool DisconnectAirPods(PairedAirPodsDevice airpods)
        {
            if (airpods == null) return false;
            bool ok1 = SendBtKsOneShot(airpods.A2dpEndpointId, false);
            bool ok2 = SendBtKsOneShot(airpods.HfpCaptureEndpointId, false);
            bool ok3 = SendBtKsOneShot(airpods.HfpRenderEndpointId, false);
            return ok1 || ok2 || ok3;
        }

        public static bool SetDefaultEndpoint(string endpointId)
        {
            if (string.IsNullOrEmpty(endpointId)) return false;
            try
            {
                var policy = (IPolicyConfig)new CPolicyConfigClient();
                int hr0 = policy.SetDefaultEndpoint(endpointId, ERole.eConsole);
                int hr1 = policy.SetDefaultEndpoint(endpointId, ERole.eMultimedia);
                int hr2 = policy.SetDefaultEndpoint(endpointId, ERole.eCommunications);
                return hr0 == 0 || hr1 == 0 || hr2 == 0;
            }
            catch
            {
                return false;
            }
        }

        public static void SetStereoMusicMode(PairedAirPodsDevice airpods, string pcMicId)
        {
            if (airpods == null) return;
            if (!string.IsNullOrEmpty(airpods.A2dpEndpointId))
            {
                SetDefaultEndpoint(airpods.A2dpEndpointId);
            }
            if (!string.IsNullOrEmpty(pcMicId))
            {
                SetDefaultEndpoint(pcMicId);
            }
        }

        public static void SetCallHeadsetMode(PairedAirPodsDevice airpods)
        {
            if (airpods == null) return;
            if (!string.IsNullOrEmpty(airpods.HfpCaptureEndpointId))
            {
                SetDefaultEndpoint(airpods.HfpCaptureEndpointId);
            }
            if (!string.IsNullOrEmpty(airpods.HfpRenderEndpointId))
            {
                SetDefaultEndpoint(airpods.HfpRenderEndpointId);
            }
            else if (!string.IsNullOrEmpty(airpods.A2dpEndpointId))
            {
                SetDefaultEndpoint(airpods.A2dpEndpointId);
            }
        }

        private static IAudioEndpointVolume GetTargetVolumeInterface(PairedAirPodsDevice airpods)
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            IMMDevice target = null;
            if (airpods != null && airpods.IsA2dpActive && !string.IsNullOrEmpty(airpods.A2dpEndpointId))
            {
                en.GetDevice(airpods.A2dpEndpointId, out target);
            }
            if (target == null)
            {
                en.GetDefaultAudioEndpoint((int)EDataFlow.eRender, (int)ERole.eMultimedia, out target);
            }
            if (target == null) return null;

            Guid iidVol = typeof(IAudioEndpointVolume).GUID;
            object volObj;
            if (target.Activate(ref iidVol, CLSCTX_ALL, IntPtr.Zero, out volObj) == 0 && volObj != null)
            {
                return (IAudioEndpointVolume)volObj;
            }
            return null;
        }

        public static void SetMasterVolume(PairedAirPodsDevice airpods, float scalar)
        {
            try
            {
                if (scalar < 0f) scalar = 0f;
                if (scalar > 1f) scalar = 1f;
                var vol = GetTargetVolumeInterface(airpods);
                if (vol == null) return;
                Guid ctx = Guid.Empty;
                vol.SetMasterVolumeLevelScalar(scalar, ref ctx);
            }
            catch
            {
            }
        }

        public static void SetBalance(PairedAirPodsDevice airpods, float balanceMinus1ToPlus1)
        {
            try
            {
                if (balanceMinus1ToPlus1 < -1f) balanceMinus1ToPlus1 = -1f;
                if (balanceMinus1ToPlus1 > 1f) balanceMinus1ToPlus1 = 1f;
                var vol = GetTargetVolumeInterface(airpods);
                if (vol == null) return;
                uint ch;
                if (vol.GetChannelCount(out ch) != 0 || ch < 2) return;

                float master;
                vol.GetMasterVolumeLevelScalar(out master);
                if (master < 0.01f) return;

                float leftRatio = balanceMinus1ToPlus1 <= 0f ? 1f : (1f - balanceMinus1ToPlus1);
                float rightRatio = balanceMinus1ToPlus1 >= 0f ? 1f : (1f + balanceMinus1ToPlus1);
                Guid ctx = Guid.Empty;
                vol.SetChannelVolumeLevelScalar(0, master * leftRatio, ref ctx);
                vol.SetChannelVolumeLevelScalar(1, master * rightRatio, ref ctx);
            }
            catch
            {
            }
        }

        public static void SetMute(PairedAirPodsDevice airpods, bool mute)
        {
            try
            {
                var vol = GetTargetVolumeInterface(airpods);
                if (vol == null) return;
                Guid ctx = Guid.Empty;
                vol.SetMute(mute, ref ctx);
            }
            catch
            {
            }
        }
    }
}
