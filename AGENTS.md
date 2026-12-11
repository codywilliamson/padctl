# padctl agent guide

padctl programs a Vaydeer 9-key keypad from a JSON layout file. It is a NativeAOT .NET 10 command-line tool for Windows: one native binary, fast startup, output that reads well in a terminal and stays clean when piped or read by an agent. Read [docs/specs/cli.md](docs/specs/cli.md) before changing behavior and [docs/decisions.md](docs/decisions.md) before reopening a settled choice.

## Status

Built on the `s3-cli` template, with the differences listed in [docs/decisions.md](docs/decisions.md). Tested on one device: the 9-key pad, firmware 1.1.1. The wire format is in [docs/protocol.md](docs/protocol.md).

## Rules for the pad

- Never send the firmware command `0xFC`. It is not in `PadCommand` on purpose.
- `apply` is the only command that writes, and only with `--yes`. Do not run `padctl apply ... --yes` against a real pad unless the owner asked for that layout.
- A layout file is validated whole before the pad is opened. Keep it that way.
- Tests never need a pad. Commands reach it through `IPadPort`, and `tests/Padctl.Tests/FakePad.cs` answers real reports. Add to the fake when you add a command byte.
- `/backup/` and `/layouts/` are gitignored because they hold local paths. Do not commit them.

## Layout

- `src/Padctl/Cli/` has the command wiring and the single error boundary. `CliEnvironment.cs` is the only file that touches `Console` and `Environment`.
- `src/Padctl/Features/<Command>/` is one vertical slice per command: `sealed class XCommand(RunContext run)` with `RunAsync(XOptions, CancellationToken)`.
- `src/Padctl/Protocol/`, `Device/` and `Layouts/` are the wire format, the HID transport and the layout file. They must not depend on `Shared/Output`, because the widget compiles them too.
- `src/Padctl/Shared/` holds only what two or more features use: output, json, the exit codes and the one exception type.
- `src/Padctl.Widget/` is the tray widget. It links the three pad folders and only reads.
- `tests/Padctl.Tests/` is TUnit: pure logic plus real-tool tests in temp dirs.
- `tests/Padctl.E2E/` drives the published native exe and enforces the CLI spec.

## Agents are a first-class user

- Agent mode (`--agent`, or `CLAUDECODE`, `CODEX_SANDBOX` or `CODEX_SANDBOX_NETWORK_DISABLED`) prints plain output, never prompts, and puts one summary line on stderr. Anything that would prompt exits 2 with a hint naming `--yes`.
- Every data command takes `--json`: one object per line, snake_case, sorted, relative paths. Errors are JSON on stderr in that mode.
- Hints carry a label: `try: padctl export > layout.json` is a literal next command, `fix: unplug and replug the keypad` says what to repair.
- Spec: [docs/specs/cli.md](docs/specs/cli.md).

## Rules that came from spikes

- Never start a live widget (spinner, progress) when stdout is redirected. Frames leak into the output. Only `PrettyReporter` does live work, and it is only built on a terminal.
- Plain mode emits zero ESC bytes, including for hostile file names and user text (`ControlChars.Clean`). The tests check it.
- Results go to stdout. Progress, warnings, errors and the agent footer go to stderr.
- Features never read `Console`, `Environment` or `DateTime.Now`. Take them from `CliEnvironment`.
- `XenoAtom.CommandLine` rejects root positionals once subcommands exist. Keep positionals on the commands.
- The parser reports bad args as exit 1. `PadctlApp` maps that to 2, so only commands decide a real exit 1.
- All JSON goes through a source-generated `JsonSerializerContext` of records.
- Any new dependency must publish under NativeAOT with zero IL2xxx/IL3xxx warnings. Check before adding it.
- Lock files are on, except for the exe project: `PublishAot` adds a host-RID ILCompiler pack, so its lock file would differ per OS. Refresh the others after an SDK bump.

## Principles

- Every task has a runnable pass/fail check: a test, a build exit code, or the native exe. "Looks done" is not done.
- Evidence over assertion. Show the command and its output, and label guesses as guesses.
- KISS, SRP, YAGNI. Small files, one job each, sealed classes, primary constructors.
- One obvious way to do each thing. Follow the existing pattern.
- New decisions go in [docs/decisions.md](docs/decisions.md) with the evidence that settled them.
- Conventional commits, lowercase, one concern per commit.

## The loop

`dotnet build.cs <target>` runs every step: `restore`, `build`, `test`,
`e2e`,
`publish` (the exe and the widget), `ci`. A change is done when `dotnet build.cs ci` passes against the native exe, not just the JIT build. On Windows, NativeAOT linking needs the VS C++ build tools, and `build.cs` puts `vswhere.exe` on PATH for its child processes.

Run from an agent (`--agent`, `CLAUDECODE`, any `CODEX_`-prefixed variable or a redirected stdout), `build.cs` prints one line per step and only shows the output of the step that failed. Full logs are in `artifacts/logs/<step>.log`. Pass `--verbose` to stream everything.

## Security rules

- Workflows keep `permissions: contents: read` at the top and elevate per job only. Never widen the top-level block, and never add `pull_request_target`.
- Every action is pinned to a full 40 char commit SHA with a `# vX.Y.Z` comment. Resolve the SHA from the tag with `gh api repos/<owner>/<repo>/git/ref/tags/<tag>` (follow annotated tags to the commit). Never type one from memory.
- No `${{ }}` expression inside a `run:` script. Pass it through `env:` and read the variable.
- Checkout steps set `persist-credentials: false`.
- Do not commit secrets, tokens or `.env` files. Bump pins deliberately and re-resolve the SHA, do not unpin.

## Issues and pull requests

- Issues labeled `agent-ready` have an exact repro and an acceptance check. Pick those first, and run the acceptance check before and after your change. If the check is missing or unclear, comment on the issue and add `needs-repro` instead of guessing.
- Reference the issue in the commit (`fix: handle empty dir (#12)`) and in the pull request.
- Fill in the pull request template. It asks for `dotnet build.cs ci`, tests, and spec and skill updates when output changes.
- Bug reports must carry the version (`padctl --version`), OS, exact command and output. Ask for `--json` or `--plain` output when pasted text has escape codes.

## Repo setup

`dotnet run eng/github-setup.cs -- --dry-run` prints what it would change, and `dotnet run eng/github-setup.cs` applies it through the `gh` CLI: labels from `.github/labels.yml`, private vulnerability reporting, secret scanning with push protection, Dependabot alerts and security updates, permission for Actions to create and approve pull requests (release-please needs it), and a ruleset on `main` that requires a pull request and the `ci` check, with a bypass for repo admins. It is idempotent, so run it again after editing the labels. It needs `gh` logged in with admin rights on the repo. Agents should only run it with `--dry-run` unless the owner asks.

Release PRs opened by release-please with the default `GITHUB_TOKEN` do not trigger `ci`, so the required check never reports on them. The owner merges them with the admin bypass, or sets a PAT or GitHub App token on the release-please step.
-->
