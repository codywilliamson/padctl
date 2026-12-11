# CLI spec

Reference for every command, flag and output mode. Behavior described here is the contract the tests check. When behavior and spec disagree, fix one of them in the same change.

## Commands

| command | does | touches the pad |
|---|---|---|
| `padctl show [file]` | Draw each key and what it does as a grid. With a layout file, draw that instead. | reads, or not at all with a file |
| `padctl export` | Print the pad's layers as a layout file. | reads |
| `padctl apply <file>` | List what the layout file would change. With `--yes`, store it, read it back and compare. | reads, writes only with `--yes` |
| `padctl info` | Key count, firmware, bootloader and layer counts. | reads |
| `padctl dump` | Every key as raw type and value bytes. | reads |
| `padctl listen` | Print key events as the pad sends them. | reads |
| `padctl doctor` | Check that the pad is plugged in and answering, with a fix for a failure. | reads |
| `padctl skill` | Print the agent skill (`skills/padctl/SKILL.md`, embedded in the exe) to stdout. | no |
| `padctl help [command]` | The same text as `padctl <command> --help`. | no |

`apply` is the only command that writes, and only with `--yes`. Nothing sends the firmware-update command (`0xFC`).

## Flags

| flag | commands | meaning |
|---|---|---|
| `--yes` | `apply` | Write the changes. Without it `apply` is a dry run that exits 0. |
| `--open` | `show` | Also write the grid to `padctl-keys.html` in the temp folder and open it in the browser. |
| `--seconds <n>` | `listen` | Stop after `n` seconds. Default is until ctrl+c. Not a whole number of 0 or more is a usage error. |
| `--passive` | `listen` | Don't send the connect command first. |
| `--json` | every command but `skill` and `help` | JSON on stdout, one object per line. Errors go to stderr as JSON. |
| `--agent` | all | Force agent mode, even without an agent env var. |
| `--plain` | all | Plain output even on a terminal. |
| `--verbose` | all | Print every frame sent to (`>`) and received from (`<`) the pad on stderr, as hex, and turn live widgets off. |
| `--help` | all | One screen: usage, flags, examples and the exit codes. Every command has its own examples. No line is longer than 80 columns. |
| `--version` | root | Print the version and the runtime identifier: `0.3.0 (win-x64)`. The first word is the version. |

## Output modes

| mode | when | shape |
|---|---|---|
| json | `--json` | One JSON object per line, snake_case keys. |
| plain | `--plain`, `CI` set, or stdout redirected | No escape bytes, stable line prefixes, no live widgets. |
| agent | `--agent`, or an agent env var: `CLAUDECODE`, `CODEX_SANDBOX`, `CODEX_SANDBOX_NETWORK_DISABLED` | Plain output, never prompts, plus one summary line on stderr. |
| pretty | everything else (a terminal) | Dimmed labels in one column, a spinner per `doctor` check, one summary line. `NO_COLOR` drops color. |

The first match wins, in this order: `--json`, `--plain`, agent flag or env var, `CI` or redirected stdout, pretty. Only pretty mode may start live widgets.

Results go to stdout. Progress, warnings, errors and the agent footer go to stderr.

Key and layer names come from the pad or a file. Control bytes in them are replaced with `?` before they are printed, in every text mode.

### Pretty output

Color carries meaning and nothing else: green for a pass, red for a failure, yellow for a warning, dim for labels and times. Every run but `export` and `listen` ends with one summary line: `✓ 9 keys, firmware 1.1.1 in 12ms` for `info`, `✓ wrote 2 changes, read back and verified in 1.4s` for `apply`, `✓ all checks passed in 40ms` for `doctor`. `export` prints only the file, so redirecting it is safe on a terminal too. The unit tests render `info` and `doctor` into a fixed-width in-memory terminal (`FakeTerminal`) and compare the text.

### Plain and agent output

| command | stdout |
|---|---|
| `info` | `keys 9`, `firmware 1.1.1`, `bootloader 0.2.1`, `active_layer 0`, `layers 1`, `max_layers 6`, one per line. |
| `show` | Per layer a `layer 0 'Layer1'` line, then a box-drawing grid with three lines per key: its number, its name, what it sends. Cells are 22 characters wide and longer text ends in `…`. |
| `export` | The layout file, indented. |
| `apply` | One `change layer 0 key 1: <before> -> <after>` line per change, then `written true` or `written false`. |
| `dump` | Per layer a `layer 0 'Layer1'` line, then one `key 0 type 1 sub 255 trigger 0 name 'Mute' values 5b124b` line per key. |
| `listen` | One `event <ms> layer <n> key <n> kind <n> raw <hex>` line per event (`event <ms> undecoded raw <hex>` for a report that is not a key event), flushed as it arrives, then `events <count>`. |
| `doctor` | A title, then one line per check: `ok name (1.2s)  detail`, `- name (skipped: why)` or `FAILED name (0.4s)`, and a final `done:` or `failed:` line. |

`apply` without `--yes` also says on stderr how to go on: `dry run: 2 changes not written, pass --yes to write them`. `listen` says `listening (connected)` on stderr before the first event.

Agent mode adds one footer line on stderr, always last: `apply: 2 changes, dry run, 412ms`, `show: 1 layer, 9 keys, 3ms`, `info: 9 keys, firmware 1.1.1, 9ms`.

### JSON shapes

`info --json`:

```json
{"keys":9,"firmware":"1.1.1","bootloader":"0.2.1","active_layer":0,"layers":1,"max_layers":6}
```

`show --json`. `columns` is how many keys make one row. Keys are in the pad's order.

```json
{"layers":[{"layer":0,"name":"Layer1","columns":3,"keys":[{"number":0,"title":"Mute","detail":"win+alt+k"}]}]}
```

`apply --json`. `changes` are the same sentences plain mode prints. `written` is false for a dry run and when there was nothing to change. `verified` is true once the read-back matched.

```json
{"changes":["layer 0 key 0: unassigned -> chord win+alt+k 'Mute'"],"written":false,"verified":false}
```

`export --json` is the layout file on one line. `dump --json`, with `values` as hex:

```json
{"layers":[{"layer":0,"name":"Layer1","keys":[{"key":0,"type":1,"sub_type":255,"trigger":0,"name":"Mute","values":"5b124b"}]}]}
```

`listen --json` prints one object per event. `raw` is the whole report. `layer`, `key` and `kind` are left out when it was not a key event.

```json
{"ms":812.4,"layer":0,"key":3,"kind":1,"raw":"00fb03000301fa00000000000000000000"}
```

`doctor --json` prints one `step` object per check (`pad`, `firmware`, `events`), then one `done` object. `ms` is the elapsed time. A failed step carries `error` and `hint` and the run exits 1. A skipped step says why in `detail`.

```json
{"event":"step","name":"pad","status":"ok","ms":3,"detail":"usb 0483:5752"}
{"event":"step","name":"firmware","status":"ok","ms":9,"detail":"1.1.1, bootloader 0.2.1, 1 of 6 layers, 9 keys"}
{"event":"step","name":"events","status":"ok","ms":1,"detail":"key events readable"}
{"event":"done","ok":true,"summary":"all checks passed","ms":14}
```

Keys keep the order shown and apostrophes are written as is. There is no `schema_version` field: a shape only ever gains keys, never loses or renames one, and a breaking change is recorded in `docs/decisions.md`. Read what you need and ignore the rest.

In json mode an expected failure prints this to stderr instead of text. `hint` is omitted when there is none.

```json
{"error":"keypad not found","hint":"fix: plug in the Vaydeer 9-key keypad (usb 0483:5752)","exit_code":5}
```

Errors from the argument parser itself (a missing positional, an unknown flag) are text on stderr, still exit 2.

### Errors

Text mode prints `padctl: message` to stderr, naming the value that was wrong, then one indented line with the hint. The hint carries its own label: `try: padctl export > layout.json` is a literal next command, `fix: unplug and replug the keypad` says what to repair. A failed `doctor` check prints its message and fix the same way.

A layout file is checked whole before the pad is opened, so an unknown key name or a wrong key count never leaves the pad half written. A write that the read-back does not confirm prints one `warning: not stored: <change>` line per difference and exits 6.

### Prompts

Nothing blocks on input, and no command prompts. `apply` asks for `--yes` by doing a dry run instead of a question, so a script, an agent and a terminal all see the same thing. `RunContext.Confirm` and exit code 4 come from the template this CLI is built on and are covered by `RunContextTests`.

## Exit codes

| code | meaning |
|---|---|
| 0 | Success, including an `apply` dry run. |
| 1 | A command ran and failed, for example a `doctor` check. |
| 2 | Usage error: bad arguments, unknown command, a layout file that is missing or not valid. |
| 3 | Cancelled with ctrl+c. `listen` ending on ctrl+c is its normal end and exits 0. |
| 4 | Declined a confirmation. Not used by any command today. |
| 5 | Keypad not found. |
| 6 | The keypad refused a command, did not answer, or held something else after a write. |

## Agent skill

`skills/padctl/SKILL.md` teaches an agent when to use the tool, the commands, the layout file, the JSON shapes and the exit codes. `padctl skill` prints it, so `padctl skill > ~/.claude/skills/padctl/SKILL.md` installs it. An e2e test fails when a command listed in `--help`, or an exit code, is missing from the skill.