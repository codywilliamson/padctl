# padctl

padctl programs a Vaydeer 9-key keypad from a JSON file, without the vendor's app. It reads the pad's layers out, you edit them, and it stores them back in the pad's own memory. Keys you program keep working on any computer the pad is plugged into, with nothing installed there.

It is a single 2 MB Windows exe. It is not affiliated with Vaydeer.

## Get it

Download `padctl-<version>-win-x64.zip` from [Releases](https://github.com/codywilliamson/padctl/releases), unzip it, and run `padctl.exe` from a terminal. There is no installer and nothing else to set up. A `.sha256` file sits beside each zip.

## Program a key

Plug the pad in and save what it holds now. Keep this file; it is also your backup.

```powershell
padctl export > layout.json
```

A layer is a name and nine keys, in the pad's own key order. An empty object is an unassigned key.

```json
{
  "layers": [
    {
      "name": "Layer1",
      "keys": [
        { "name": "Mute", "chord": ["win", "alt", "k"] },
        { "name": "Mute in Teams", "chord": ["ctrl", "shift", "m"] },
        { "name": "Lock", "chord": ["win", "l"] },
        { "name": "Shrug", "text": "¯\\_(ツ)_/¯" },
        { "name": "Copy line", "macro": { "mode": "once", "steps": ["tap home", "down shift", "tap end", "up shift", "down ctrl", "tap c", "up ctrl"] } },
        {}, {}, {}, {}
      ]
    }
  ]
}
```

Run `apply` to see what would change. It writes nothing yet.

```
> padctl apply layout.json
layer 0 key 0: unassigned -> chord win+alt+k 'Mute'
layer 0 key 3: unassigned -> chord ctrl+shift+m 'Mute in Teams'
dry run: 2 changes not written, pass --yes to write them
```

Pass `--yes` to store it. padctl then reads the pad back and compares it with the file.

```
> padctl apply layout.json --yes
layer 0 key 0: unassigned -> chord win+alt+k 'Mute'
layer 0 key 3: unassigned -> chord ctrl+shift+m 'Mute in Teams'
wrote 2 changes, read back and verified
```

A key name it doesn't know stops the run before anything is sent to the pad:

```
> padctl apply layout.json
padctl: layer 0 key 2 has unknown key 'hyper'
hint: names look like ctrl, shift, alt, win, a, 7, f5, enter
```

`apply` stores every layer in the file, and the file's layer count becomes the pad's layer count. To put things back, apply the export you saved first.

## What a key can be

| Field | Stores | Notes |
|---|---|---|
| `chord` | Keys pressed together | One to several names. A single name is a plain key. |
| `text` | A string the pad types | Stored as UTF-16. How well non-ASCII types depends on the firmware and the host. |
| `macro` | Key presses and releases played in order | `mode` is `once`, `repeat` (while held) or `toggle`. Steps are `down <key>`, `up <key>` or `tap <key>`, each with an optional wait in ms after it (default 50, range 5 to 60000). |
| `raw` | Any other key kind, byte for byte | What `export` emits for launcher, mouse and layer-switch keys. Round-trips untouched. |
| `name` | A label, up to 16 characters | Stored on the pad. Optional. |

A key sets at most one of `chord`, `text`, `macro` and `raw`.

Key names, for chords and macro steps: `a`-`z`, `0`-`9`, `f1`-`f12`, `ctrl`, `shift`, `alt`, `win`, `rctrl`, `rshift`, `ralt`, `rwin`, `enter`, `esc`, `space`, `tab`, `backspace`, `delete`, `insert`, `home`, `end`, `pageup`, `pagedown`, `left`, `right`, `up`, `down`, `printscreen`, `pause`, `capslock`, `numlock`, `scrolllock`, `menu`, `num0`-`num9`, `num+`, `num-`, `num*`, `num/`, `num.`, `numenter`, and the punctuation keys `` ; = , - . / ` [ \ ] ' ``.

Launcher keys (open a file, folder, URL or app) are the one kind that does not travel. The pad only tells the vendor app which key was pressed, and the app opens the path, so they do nothing on a machine without that app.

## Commands

| Command | Does |
|---|---|
| `padctl info` | Key count, firmware and bootloader versions, layer count |
| `padctl show [file] [--open]` | Draws each key and what it does as a grid. `--open` puts the same grid in a browser page you can print. Given a layout file, draws that and needs no pad. |
| `padctl export` | Prints the pad's layers as a layout file |
| `padctl apply <file> [--yes]` | Shows the changes, and with `--yes` stores them and verifies |
| `padctl dump` | Every key as raw type and value bytes |
| `padctl listen [--seconds N]` | Prints the events the pad sends the host |

```
> padctl show examples/mute.json
```

The grid numbers keys left to right from the top left, the same order as the `keys` array in a layout file. Key 0 is confirmed as top left on the 9-key pad; the rest of the order is assumed.

Exit codes: `0` success, `1` failed, `2` usage or a bad layout file, `3` keypad not found, `4` the keypad refused or didn't answer.

## See your keys on screen

`padwidget.exe` is a small always-on-top window that draws the pad as a grid of keycaps, one per key, with its name and what it sends. It lives in the system tray.

Download `padwidget-<version>-win-x64.zip` from [Releases](https://github.com/codywilliamson/padctl/releases), unzip the folder anywhere and run `padwidget.exe`. The folder carries the Windows App Runtime, so there is nothing to install.

- Click the tray icon to show or hide the window. It reads the pad again each time it is shown.
- Drag the window by its background. It remembers where you left it.
- Right-click the tray icon to read the pad again or quit.

It only reads the pad. With no pad plugged in it says so, and reads again the next time you show it. It is built on [Microsoft.UI.Reactor](https://github.com/microsoft/microsoft-ui-reactor), which is an experimental preview.

## What it has been tested on

One device: the 9-key pad (USB `0483:5752`, product string "9-key Smart Keypad"), firmware 1.1.1, bootloader 0.2.1, on Windows 11. Export, dry run, writes and read-back are confirmed there, and a chord key and a `once` macro have each been confirmed by pressing them. Text keys and the `repeat` and `toggle` macro modes have not been confirmed by a press yet.

The 1, 4 and 6-key pads share the vendor app and very likely the protocol, but nobody has run padctl against one. `padctl info` and `padctl export` only read, so they are a safe first test.

padctl never sends the firmware-update command. The worst a bad write can do is leave a layer's key assignments wrong, which applying your saved export fixes.

## Build it

You need the .NET 10 SDK and the Visual Studio C++ build tools, which NativeAOT links with.

```powershell
dotnet build.cs ci
```

That restores, builds, runs the unit tests, publishes `artifacts/publish/padctl.exe` and the widget into `artifacts/widget`, and runs the end-to-end checks against that exe. None of it needs a pad plugged in.

The wire format is written up in [docs/protocol.md](docs/protocol.md).

## License

MIT. See [LICENSE](LICENSE).
