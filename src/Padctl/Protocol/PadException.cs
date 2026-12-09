using Padctl.Cli;

namespace Padctl.Protocol;

sealed class PadException(string message, string? hint = null, ExitCode exitCode = ExitCode.DeviceError) : Exception(message)
{
    public string? Hint { get; } = hint;

    public ExitCode ExitCode { get; } = exitCode;
}
