# Vaydeer keypad protocol

Worked out by reading how the vendor's desktop app talks to the pad, then confirmed against a 9-key pad on firmware 1.1.1. Entries marked unconfirmed come from the app alone and have not been sent to hardware by padctl.

## USB interfaces

The pad is a composite HID device, vendor `0x0483`, product `0x5752`.

| Interface | Usage page / usage | Report bytes in / out | Role |
|---|---|---|---|
| 0 | `0xFF00` / `0x01` | 65 / 65 | Commands and replies |
| 1 | `0x0001` / `0x06` | 13 / 2 | Keyboard |
| 2 | `0xFF00` / `0x02` | 17 / 0 | Events from the pad |
| 3 | mouse, consumer control, system control | 5, 3, 3 / 0 | Mouse and media keys |

Report lengths include the report id byte, which is always 0.

## Frame

Every command, reply and event uses one frame, placed after the report id and zero padded to the report length.

| Offset | Field |
|---|---|
| 0 | Command |
| 1 | Data length `n` |
| 2 | `n` data bytes |
| 2 + n | XOR of every byte before it |

A reply repeats the command byte. Its first data byte is a status, where `0x00` is success.

`60 00 60` asks for product info. The pad answers `60 0c 00 01 09 01 01 01 00 02 01 00 01 06 61`.

## Commands

| Command | Request data | Reply data after the status byte |
|---|---|---|
| `0xFD` connect | none | `00 01` |
| `0xFE` disconnect | none | none |
| `0x60` product info | none | type, key count, firmware x3, bootloader x3, active layer, layer count, max layers |
| `0x61` set key | see below | none |
| `0x62` read key | see below | see below |
| `0x63` read layers | none | active layer, layer count, max layers (unconfirmed) |
| `0x64` switch layer | layer | none (unconfirmed) |
| `0x65` begin layer | layer, last layer index, name | none |
| `0x66` end layer | layer, last layer index | none |
| `0x67` layer name | layer | name |
| `0xFC` firmware update | `FF` to start, then 16-byte chunks, `FE` to end | unconfirmed, and padctl never sends it |

Names are UTF-16 big endian with no terminator, at most 16 characters.

## Storing a layer

The vendor app never stores one key alone. It sends `0x65`, then all nine keys, then `0x66`, for every layer. padctl does the same.

Each key is a run of `0x61` commands:

1. Head: `FF`, layer, key, type, sub type, trigger, then the key name.
2. Values: a packet number, then up to 60 value bytes. Packet numbers start at 0 and wrap after 15.
3. End: `FE`.

The chord Win+Alt+K on layer 0, key 0, named "Mute" is three commands with these data blocks:

```
ff 00 00 01 ff 00 00 4d 00 75 00 74 00 65
00 5b 12 4b
fe
```

## Reading a key

Send `0x62` with `FF`, layer, key. The reply is status, one unknown byte, type, sub type, trigger, then the name.

Then send `0x62` with a packet number, layer, key, counting up from 0 and wrapping after 15. Each reply is status, one byte, then value bytes. A reply whose second byte is `FE` ends the key.

## Key types

| Type | Kind | Sub type | Values |
|---|---|---|---|
| 0 | Single key | `FF` | One key code. `00` is unassigned. |
| 1 | Multi key | `FF` | Key codes pressed together |
| 2 | Text | 0 UTF-16, 1 GBK, 2 handled by the vendor app | The encoded string |
| 3 | Launcher | `FF` | 0 file, 1 folder, 2 URL, 3 app, then the path as UTF-16. The host app does the opening. |
| 4 | Mouse | `FF` | Button, click count x2, interval x2 (unconfirmed) |
| 5 | Macro | 0 once, 1 repeat while held, 2 toggle, 3 sequence | Four-byte records: key code, 0 down or 1 up, then the wait after it in ms, low byte first. The vendor app allows 5 to 60000 ms and defaults to 50. Sub type 3 is unconfirmed. |
| 6 | Layer switch | `FF` | 0 previous layer, 1 next layer (unconfirmed) |

Trigger is 0 for on press. The app also defines 1 for held and 2 for on release.

Key codes are Windows virtual-key codes: `A` is `0x41`, `F1` is `0x70`, Ctrl `0x11`, Shift `0x10`, Alt `0x12`, left Win `0x5B`. The vendor app adds four of its own for the right-hand side: right Shift `0x15`, right Ctrl `0x16`, right Alt `0x17`, numpad Enter `0x18`.

## Events

Interface 2 carries frames with command `0xFB` and three data bytes: layer, key, event kind. The vendor app uses them to run launcher keys. padctl's `listen` decodes them, but a live capture on hardware has not been confirmed yet.
