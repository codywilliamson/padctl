namespace Padctl.Shared;

public enum ExitCode
{
    Success = 0,
    Failed = 1,
    Usage = 2,
    Aborted = 3,
    Declined = 4,
    DeviceNotFound = 5,
    DeviceError = 6,
}
