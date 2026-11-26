# BudBuddy Technical Notes

## 1. Apple Continuity BLE Proximity Pairing (`0x07`)

AirPods broadcast unencrypted Bluetooth Low Energy advertisements under Apple's Company ID `0x004C`. `AirPodsBleParser.TryParse` in `src/Services/BleAirPodsWatcher.cs` parses paired-mode (`0x01`) payloads:

| Byte Offset | Field | Decoding |
| :--- | :--- | :--- |
| `0` | Continuity Type | `0x07` = Proximity Pairing |
| `1` | Payload Length | Remaining length (typically `0x19` = 25 bytes) |
| `2` | Mode | `0x01` = Paired mode (`0x00` = setup/unpaired ignored) |
| `3..4` | Model / Product ID | Little-endian `uint16` (`0x200E` = AirPods Pro, `0x2024` = AirPods Pro 2 USB-C, etc.) |
| `5` | Status / Orientation | `flip = (data[5] & 0x20) == 0`; bits `0x02` & `0x08` mark primary/secondary in-ear state |
| `6` | Earbud Batteries | Two 4-bit nibbles (`data[6] & 0x0F` = `curr`, `data[6] >> 4` = `anot`); `0..10` -> `value * 10%`, `0xF` -> unavailable |
| `7` | Case & Charging | Low nibble = Case battery (`0..10` or `0xF` when lid closed); high nibble bits `0x1`, `0x2`, `0x4` = `curr`, `anot`, `case` charging |
| `8` | Lid Counter | Increments on lid transitions; `CaseBattery != null` indicates lid open |
| `9` | Color Code | Enclosure color byte |

## 2. User-Mode Bluetooth Audio Control on Windows 11

- **Connect / Disconnect without Admin**: `AudioController.SendBtKsOneShot` walks Core Audio `IMMDevice` -> `IDeviceTopology` -> `IConnector::GetDeviceIdConnectedTo` -> `IKsControl` and invokes `KSPROPSETID_BtAudio` (`{7FA06C40-B8F6-4C7E-8556-E8C33A12E54D}`) with `KSPROPERTY_ONESHOT_RECONNECT` (`0`) or `KSPROPERTY_ONESHOT_DISCONNECT` (`1`).
- **Default Audio Switching**: Uses `CPolicyConfigClient` / `IPolicyConfig::SetDefaultEndpoint` across `eConsole`, `eMultimedia`, and `eCommunications`.
- **Volume & L/R Balance**: Uses `IAudioEndpointVolume` master scalar and per-channel scalars (`0` = Left, `1` = Right).
