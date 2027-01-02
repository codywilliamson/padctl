# padctl

padctl programs a Vaydeer 9-key keypad from a JSON file, without the vendor's app. It reads the pad's layers out, you edit them, and it stores them back in the pad's own memory. Keys you program keep working on any computer the pad is plugged into, with nothing installed there.

It is a single 2 MB Windows exe. It is not affiliated with Vaydeer.

## Get it

Download `padctl-<version>-win-x64.zip` from the [latest release](https://github.com/codywilliamson/padctl/releases/latest), unzip it, and run `padctl.exe` from a terminal. There is no installer and nothing else to set up.

Each zip has a `.sha256` file and a build provenance attestation. To check one:

```powershell
gh attestation verify padctl-<version>-win-x64.zip --repo codywilliamson/padctl
```

See [SECURITY.md](SECURITY.md) for details.

## Program a key

Plug the pad in and export its current layout in an empty folder. Keep `backup.json` untouched and edit only `layout.json`.

```powershell
padctl export > backup.json
Copy-Item backup.json layout.json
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

Run `apply` to preview the changes without writing to the pad. In this example, the first two keys were unassigned and everything else already matched the file.

```
> padctl apply layout.json
change layer 0 key 0: unassigned -> chord win+alt+k 'Mute'
change layer 0 key 1: unassigned -> chord ctrl+shift+m 'Mute in Teams'
written false
dry run: 2 changes not written, pass --yes to write them
```

Pass `--yes` to store it. padctl then reads the pad back and compares it with the file.

```
> padctl apply layout.json --yes
change layer 0 key 0: unassigned -> chord win+alt+k 'Mute'
change layer 0 key 1: unassigned -> chord ctrl+shift+m 'Mute in Teams'
written true

✓ wrote 2 changes, read back and verified in 1.4s
```

A key name it doesn't know stops the run before anything is sent to the pad:

```
> padctl apply layout.json
padctl: layer 0 key 2 has unknown key 'hyper'
  fix: names look like ctrl, shift, alt, win, a, 7, f5, enter
```

`apply` stores every layer in the file, and the file's layer count becomes the pad's layer count. To restore the original layout, preview it with `padctl apply backup.json`, then run `padctl apply backup.json --yes`.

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
| `padctl show [file] [--open]` | Draws each key and what it does as a grid. `--open` also puts the grid in a browser page you can print. Given a layout file, draws that and needs no pad. |
| `padctl export` | Prints the pad's layers as a layout file |
| `padctl apply <file> [--yes]` | Shows the changes, and with `--yes` stores them and verifies |
| `padctl info` | Key count, firmware and bootloader versions, layer count |
| `padctl doctor` | Checks the pad is plugged in and answering, and says how to fix it when it is not |
| `padctl dump` | Every key as raw type and value bytes |
| `padctl listen [--seconds N]` | Prints the events the pad sends the host |
| `padctl help <command>` | Flags and examples for one command |

```
> padctl show examples/mute.json
```

The grid numbers keys left to right from the top left, the same order as the `keys` array in a layout file. Key 0 is confirmed as top left on the 9-key pad; the rest of the order is assumed.

Exit codes: `0` success, `1` failed, `2` usage or a bad layout file, `3` cancelled, `4` declined, `5` keypad not found, `6` the keypad refused or didn't answer. Before 0.3.0 the last two were `3` and `4`.

## Scripts and agents

The same command prints differently depending on who is reading.

| mode | when | what you get |
|---|---|---|
| pretty | a terminal | color and a summary line |
| plain | `--plain`, `CI` set, or stdout is piped | no escape codes, stable line prefixes |
| json | `--json` | one JSON object per line, snake_case keys |

Results go to stdout. Progress, warnings and errors go to stderr, and with `--json` an error is JSON too:

```
> padctl info --json
{"keys":9,"firmware":"1.1.1","bootloader":"0.2.1","active_layer":0,"layers":1,"max_layers":6}

> padctl export --json
{"error":"keypad not found","hint":"fix: plug in the Vaydeer 9-key keypad (usb 0483:5752)","exit_code":5}
```

`--verbose` prints every frame sent to and from the pad. Agent mode (`--agent`, or the `CLAUDECODE` or `CODEX_SANDBOX` env vars) is plain output plus one summary line on stderr. `padctl skill` prints the agent skill for this tool:

```powershell
padctl skill > $HOME\.claude\skills\padctl\SKILL.md
```

Every shape is written down in [docs/specs/cli.md](docs/specs/cli.md).

## See your keys on screen

`padwidget.exe` is a small always-on-top window that draws the pad as a grid of keycaps, one per key, with its name and what it sends. It lives in the system tray.

Download `padwidget-<version>-win-x64.zip` from the [latest release](https://github.com/codywilliamson/padctl/releases/latest), unzip the folder anywhere and run `padwidget.exe`. The folder carries the Windows App Runtime, so there is nothing to install.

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

That restores, builds, publishes `artifacts/publish/padctl.exe` and the widget into `artifacts/widget`, runs the unit tests and runs the end-to-end tests against that exe. None of it needs a pad plugged in: the unit tests talk to a fake pad that answers the real wire format.

Single steps are `restore`, `build`, `test`, `e2e` and `publish`. See [AGENTS.md](AGENTS.md) for the layout and rules. The wire format is written up in [docs/protocol.md](docs/protocol.md).

## Contributing and security

Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request. Report vulnerabilities privately, see [SECURITY.md](SECURITY.md). Licensed under the [MIT license](LICENSE).
