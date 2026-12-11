---
name: padctl
description: Use when you need to read, draw, back up or reprogram the keys of a Vaydeer 9-key USB keypad (usb 0483:5752) on Windows, or work out why the pad is not answering, using the padctl command-line tool.
---

# padctl

A small native Windows CLI that programs a Vaydeer 9-key keypad from a JSON layout file. The layout is stored in the pad's own memory, so programmed keys work on any computer with nothing installed. Output is built for agents: plain text with no escape codes, JSON with `--json`, and a one-line summary on stderr.

Changing keys is always the same three steps: `padctl export > layout.json`, edit the file, `padctl apply layout.json --yes`. Run `apply` without `--yes` first to see the changes; it writes nothing.

## Commands

- `padctl show [file]` draws each key and what it does as a grid. With a layout file it draws that and needs no pad. `--open` also opens the grid as a page in the browser.
- `padctl export` prints the pad's layers as a layout file. Save it, it is also the backup.
- `padctl apply <file>` lists what would change on the pad and writes nothing. `padctl apply <file> --yes` stores the layout, reads the pad back and compares. It stores every layer in the file, and the file's layer count becomes the pad's.
- `padctl info` prints key count, firmware, bootloader and layer counts.
- `padctl dump` prints every key as raw type and value bytes, for protocol work.
- `padctl listen` prints key events as the pad sends them, until ctrl+c or `--seconds <n>`.
- `padctl doctor` checks that the pad is plugged in and answering. Exit 1 means a check failed and the error says how to fix it.
- `padctl help <command>` is the same as `padctl <command> --help`: flags, examples and exit codes.
- `padctl skill` prints this file.

## Flags

- `--json` (every command above except help and skill) prints JSON on stdout, one object per line. Errors go to stderr as JSON.
- `--yes` (apply) writes the changes. Without it apply is a dry run and exits 0.
- `--open` (show) also opens the drawing in the browser. Do not pass it from an agent unless the user asked to see the page.
- `--seconds <n>` (listen) stops after `n` seconds. `--passive` skips the connect command.
- `--agent` forces agent output. `CLAUDECODE`, `CODEX_SANDBOX` and `CODEX_SANDBOX_NETWORK_DISABLED` env vars switch it on by itself.
- `--plain` forces plain output. `--verbose` prints every frame sent to and from the pad on stderr.

## The layout file

A layer is a name and one entry per key, in the pad's key order (left to right from the top left). An empty object is an unassigned key. A key sets at most one of `chord`, `text`, `macro` and `raw`.

```json
{
  "layers": [
    {
      "name": "Layer1",
      "keys": [
        { "name": "Mute", "chord": ["win", "alt", "k"] },
        { "name": "Sig", "text": "typed by the pad" },
        { "name": "Copy line", "macro": { "mode": "once", "steps": ["tap home", "down shift", "tap end", "up shift", "down ctrl", "tap c", "up ctrl"] } },
        {}, {}, {}, {}, {}, {}
      ]
    }
  ]
}
```

- `name` is a label of at most 16 characters.
- `chord` is one or more key names pressed together: `a`-`z`, `0`-`9`, `f1`-`f12`, `ctrl`, `shift`, `alt`, `win`, `enter`, `esc`, `space`, `tab`, `backspace`, `delete`, `home`, `end`, `pageup`, `pagedown`, `left`, `right`, `up`, `down`, `printscreen` and more. An unknown name is a usage error that lists examples.
- `macro.mode` is `once`, `repeat` (while held) or `toggle`. Steps are `down <key>`, `up <key>` or `tap <key>`, with an optional wait in ms after it (default 50, range 5 to 60000). `export` writes a `tap` back as a `down` and an `up`.
- `raw` is what `export` emits for key kinds padctl does not model (launcher, mouse, layer switch). Leave it as it is and it round-trips byte for byte. Launcher keys only work while the vendor's app is running.

## JSON shapes

`padctl info --json`:

```json
{"keys":9,"firmware":"1.1.1","bootloader":"0.2.1","active_layer":0,"layers":1,"max_layers":6}
```

`padctl show --json` has one entry per key. `columns` is how many keys make a row, `detail` is what the key sends:

```json
{"layers":[{"layer":0,"name":"Layer1","columns":3,"keys":[{"number":0,"title":"Mute","detail":"win+alt+k"}]}]}
```

`padctl apply layout.json --json`. `written` is false for a dry run and when there was nothing to change:

```json
{"changes":["layer 0 key 0: unassigned -> chord win+alt+k 'Mute'"],"written":false,"verified":false}
```

`padctl export --json` is the layout file on one line. `padctl dump --json` is `{"layers":[{"layer":0,"name":"Layer1","keys":[{"key":0,"type":1,"sub_type":255,"trigger":0,"name":"Mute","values":"5b124b"}]}]}`, with `values` as hex.

`padctl listen --json` prints one line per event. `layer`, `key` and `kind` are missing when a report was not a key event:

```json
{"ms":812.4,"layer":0,"key":3,"kind":1,"raw":"00fb03000301fa00000000000000000000"}
```

`padctl doctor --json` prints one line per check (`pad`, `firmware`, `events`), then a `done` line. A failed step carries `error` and `hint`, a skipped one says why in `detail`:

```json
{"event":"step","name":"pad","status":"failed","ms":3,"error":"keypad not found","hint":"fix: plug in the Vaydeer 9-key keypad (usb 0483:5752)"}
{"event":"step","name":"firmware","status":"skipped","ms":0,"detail":"no pad"}
{"event":"step","name":"events","status":"skipped","ms":0,"detail":"no pad"}
{"event":"done","ok":false,"summary":"1 problem found","ms":5}
```

Shapes only gain keys, so ignore the ones you do not know. An expected failure prints this to stderr:

```json
{"error":"layout file 'nope.json' does not exist","hint":"try: padctl export > layout.json","exit_code":2}
```

In text mode the same failure is two lines on stderr: `padctl: layout file 'nope.json' does not exist`, then `  try: padctl export > layout.json`. A `try:` hint is a command you can run, a `fix:` hint says what to repair.

## Plain output

`info` prints `keys 9`, `firmware 1.1.1`, `bootloader 0.2.1`, `active_layer 0`, `layers 1`, `max_layers 6`, one per line. `apply` prints one `change <what>` line per change, then `written true` or `written false`. `listen` prints `event <ms> layer <n> key <n> kind <n> raw <hex>` per event, then `events <count>`. In agent mode the last stderr line is a summary: `apply: 2 changes, dry run, 412ms`.

## Exit codes

| code | meaning |
|---|---|
| 0 | success, including an apply dry run |
| 1 | a command ran and failed, for example a doctor check |
| 2 | usage error or a bad layout file, the hint names the fix |
| 3 | cancelled |
| 4 | declined a confirmation |
| 5 | keypad not found, plug it in |
| 6 | the keypad refused, did not answer, or holds something else after a write |

The tool never prompts. padctl never sends the firmware-update command, so the worst a bad write can do is leave key assignments wrong, which applying a saved export fixes.

## Examples

```sh
padctl doctor
padctl show
padctl export > layout.json
padctl apply layout.json
padctl apply layout.json --yes
padctl info --json
```