using System;
using BudBuddy.Models;
using BudBuddy.Services;

namespace BudBuddy.Tests
{
    class Program
    {
        private static int _passed;
        private static int _failed;

        private static void Assert(bool cond, string name)
        {
            if (cond)
            {
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name);
            }
        }

        private static byte[] Hex(string s)
        {
            string clean = s.Replace(" ", "");
            byte[] b = new byte[clean.Length / 2];
            for (int i = 0; i < b.Length; i++)
            {
                b[i] = Convert.ToByte(clean.Substring(i * 2, 2), 16);
            }
            return b;
        }

        static void Main()
        {
            var now = DateTime.UtcNow;

            var livePacket = Hex("07 19 01 0E 20 02 F3 8F 00 00 05 E0 09 F3 C4 6D 11 74 02 CE 8B EC 22 55 B6 BB 9A");
            var t1 = AirPodsBleParser.TryParse(livePacket, -63, 0x5CE0711C93B8UL, now);
            Assert(t1 != null, "Live AirPods Pro packet parsed");
            Assert(t1.ProductId == 0x200E, "Live PID == 0x200E");
            Assert(t1.ModelKind == AirPodsModelKind.AirPodsPro, "ModelKind == AirPodsPro");
            Assert(t1.IsFlipped == true, "Flip bit 0x20 == 0 -> flipped true");
            Assert(t1.LeftBattery == 30, "Live LeftBattery == 30%");
            Assert(t1.RightBattery == null, "Live RightBattery == null (0xF)");
            Assert(t1.CaseBattery == null, "Live CaseBattery == null (0xF)");
            Assert(t1.LeftInEar == true, "Live LeftInEar == true");
            Assert(t1.RightInEar == false, "Live RightInEar == false");
            Assert(t1.LeftCharging == false && t1.RightCharging == false && t1.CaseCharging == false, "Live charging flags all false");
            Assert(t1.LidOpen == false, "Live lid closed");

            var pro2 = Hex("07 19 01 24 20 28 89 56 03 00 00 00 00 00 00 00");
            var t2 = AirPodsBleParser.TryParse(pro2, -55, 0x112233445566UL, now);
            Assert(t2 != null, "AirPods Pro 2 USB-C parsed");
            Assert(t2.ProductId == 0x2024 && t2.ModelKind == AirPodsModelKind.AirPodsPro2, "Pro 2 PID & Kind");
            Assert(t2.IsFlipped == false, "Flip bit 0x20 set -> flip false");
            Assert(t2.LeftBattery == 80 && t2.RightBattery == 90, "Pro 2 unflipped L=80 R=90");
            Assert(t2.CaseBattery == 60 && t2.LidOpen == true, "Pro 2 Case=60% & LidOpen");
            Assert(t2.LeftInEar == true && t2.RightInEar == false, "Pro 2 LeftInEar=true RightInEar=false");
            Assert(t2.RightCharging == true && t2.LeftCharging == false && t2.CaseCharging == true, "Pro 2 Right & Case charging");

            var maxPkt = Hex("07 19 01 0A 20 02 FA 1F 01 00 00 00 00 00 00 00");
            var t3 = AirPodsBleParser.TryParse(maxPkt, -50, 0x1234UL, now);
            Assert(t3 != null && t3.IsSingleUnit, "AirPods Max single-unit parsed");
            Assert(t3.LeftBattery == 100 && t3.RightBattery == 100, "AirPods Max 100% battery");
            Assert(t3.LeftCharging == true, "AirPods Max charging true");

            Assert(AirPodsBleParser.TryParse(Hex("07 19 00 0E 20 02 F3 8F 00 00 00 00"), -60, 0, now) == null, "Reject pairing mode 0x00");
            Assert(AirPodsBleParser.TryParse(Hex("10 05 01 0E 20 02 F3 8F 00 00 00 00"), -60, 0, now) == null, "Reject non-0x07 Continuity type");
            Assert(AirPodsBleParser.TryParse(Hex("07 19 01 0E 20"), -60, 0, now) == null, "Reject truncated packet");

            var btList = BleAirPodsWatcher.FindPairedBluetoothDevices();
            Assert(btList != null, "FindPairedBluetoothDevices returns list (count=" + (btList != null ? btList.Count : 0) + ")");
            var airpods = AudioController.DiscoverAirPods(btList);
            Console.WriteLine("[INFO] Discovered AirPods: " + (airpods != null ? (airpods.FriendlyName + " PID=0x" + airpods.ProductId.ToString("X4") + " Connected=" + airpods.IsBluetoothConnected) : "None"));
            Assert(airpods != null, "Discovered paired AirPods on this Windows 11 PC");
            if (airpods != null)
            {
                Assert(!string.IsNullOrEmpty(airpods.A2dpEndpointId), "AirPods A2DP endpoint discovered");
            }
            var audio = AudioController.GetAudioSnapshot(airpods);
            Assert(audio != null && !string.IsNullOrEmpty(audio.ActiveOutputName), "CoreAudio GetAudioSnapshot succeeded: " + (audio != null ? audio.ActiveOutputName : ""));
            var media = MediaController.GetSnapshot();
            Assert(media != null, "SMTC MediaController.GetSnapshot succeeded (HasSession=" + (media != null && media.HasSession) + ")");

            Console.WriteLine(string.Format("\nResults: {0} passed, {1} failed", _passed, _failed));
            Environment.Exit(_failed == 0 ? 0 : 1);
        }
    }
}
