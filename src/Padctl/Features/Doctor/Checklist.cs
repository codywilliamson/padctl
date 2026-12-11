using Padctl.Shared;
using Padctl.Shared.Output;

namespace Padctl.Features.Doctor;

// runs checks as reporter steps; a failure prints its fix and the rest still run
sealed class Checklist(IReporter reporter)
{
    public int Problems { get; private set; }

    public async Task CheckAsync(string name, Func<StepScope, Task> work)
    {
        try
        {
            await reporter.StepAsync(name, work);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            Problems++;
            reporter.Error($"{AppInfo.NAME}: {e.Message}", (e as PadctlException)?.Hint);
        }
    }
}