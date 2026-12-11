namespace Padctl.Shared;

// an expected failure with a message the user can act on, never a stack trace
public sealed class PadctlException(string message, string? hint = null, ExitCode exitCode = ExitCode.Failed) : Exception(message)
{
    public string? Hint { get; } = hint;

    public ExitCode ExitCode { get; } = exitCode;

    public static PadctlException Usage(string message, string? hint = null) => new(message, hint, ExitCode.Usage);

    // the pad answered wrongly, refused or went quiet
    public static PadctlException Device(string message, string? hint = null) => new(message, hint, ExitCode.DeviceError);

    public static PadctlException NoDevice(string message, string? hint = null) => new(message, hint, ExitCode.DeviceNotFound);
}
