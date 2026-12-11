# Decisions

Newest first. Each entry says what was decided, why, and the evidence. Superseded entries stay, marked as such.

## 2026-12-10: rebuilt on the s3-cli template

The CLI shell (command wiring, output modes, error boundary, build script, workflows, community files) now comes from `dotnet new s3-cli`. The protocol, device and layout code is unchanged. What differs from a fresh scaffold, and why:

- Windows only. The pad is reached through Win32 HID calls, so `TargetFramework` is `net10.0-windows`, the `ci` matrix is `windows-latest` alone and `publish` builds `win-x64` alone.
- Exit codes 5 (keypad not found) and 6 (keypad error) are added. Before this they were 3 and 4, which the template gives to cancelled and declined. This breaks scripts that checked 3 or 4, so the next release is 0.3.0.
- `apply` does not use the template's confirm-or-exit-2 pattern. Without `--yes` it is a dry run that exits 0, on a terminal and off one. A device write should be something you ask for by name, and a dry run is the same in a script, an agent and a terminal.
- `--trace` is gone. `--verbose` prints the frames instead, which is what the template's `--verbose` is for.
- `ProcessRunner` and the `stats` example are removed, because nothing here starts a child process. `doctor` is kept and checks the pad.
- `ResultOutput` is added to `Shared/Output`: the lines every result command writes, through `Terminal` in pretty mode.
- The widget (`src/Padctl.Widget`) is a second project the template knows nothing about. `build.cs` publishes it as its own step and `publish.yml` ships it as a second zip.
- No MCP server. Nothing calls padctl often enough inside one session to need one.

Commands reach the pad through `IPadPort`. The exe passes `HidPadPort`, the tests pass `FakePad`, which answers real reports, so the frames, packets and codecs under test are the ones the USB pad sees. Before this no command had a test, because each needed hardware.

Evidence: `dotnet build.cs ci` passes against the native exe with 109 unit tests and 17 e2e tests. Of the 86 files a fresh scaffold produces, 45 are identical here, 32 differ for the reasons above and 9 are the removed `stats` and `ProcessRunner` code and its tests. `The_readme_example_is_stored_whole` writes a chord, unicode text and a macro through `apply --yes` and reads them back. `A_pad_that_drops_the_write_fails_the_read_back` exits 6.

## 2026-12-09: a tray widget on Microsoft.UI.Reactor

`padwidget.exe` draws the pad's keys in a borderless always-on-top window with a tray icon. It compile-links the protocol, device and layout folders from the CLI project instead of sharing a library, because the CLI is the only other consumer. It carries the Windows App Runtime (`WindowsAppSDKSelfContained`), so a second machine needs nothing installed, at the cost of a 64 MB folder. Reactor is a preview, so a package bump may need code changes.

Evidence: the NativeAOT publish has zero warnings and the published exe rendered all nine keys from a live pad.

## 2026-12-09: program the pad's own memory, no host daemon

Layouts are stored on the pad (commands `0x65`, `0x61`, `0x66`), so keys work on any computer with nothing installed. A host daemon would only work where it runs. `apply` rewrites whole layers the way the vendor app does, then reads every key back. padctl never sends the firmware command `0xFC`.

Launcher keys are the exception: the pad only tells the vendor app which key was pressed, so they are kept byte for byte as `raw` and do nothing without that app.

Evidence: key 0 as `win+alt+k` toggled the microphone and muted Teams, and a `once` macro typed its text, each confirmed by a press. The wire format is in [protocol.md](protocol.md).

## 2026-12-09: NuGet advisories are warnings locally, errors in CI

The SDK ships `Microsoft.DotNet.ILCompiler`, so an advisory on it (GHSA-p3jp-9v83-76w9 on 10.0.12, SDK 10.0.401) can't be fixed by bumping a package. `Directory.Build.props` keeps NU1901-NU1904 as warnings unless `CI=true`. `Padctl.csproj` also pins `RuntimeFrameworkVersion` to 10.0.16, which removes the vulnerable pack. The widget can't use that pin (it repins the Windows SDK reference, NU1505), so it moves only `KnownILCompilerPack`. Drop both once the SDK moves past 10.0.12.

## 2026-12-09: NativeAOT with the XenoAtom stack

The tool publishes as one NativeAOT binary and uses `XenoAtom.CommandLine` for parsing and `XenoAtom.Terminal` for output. JSON is source-generated, and there is no hosting, DI container or logging framework.