using Padctl.Protocol;

namespace Padctl.Device;

// connect, do the work, and always disconnect, so the pad never stays in its configuring state
static class PadSession
{
    public static async Task<T> RunAsync<T>(IPadPort port, Action<string>? trace, Func<PadLink, ProductInfo, Task<T>> work, CancellationToken ct)
    {
        using var link = PadLink.Open(port, trace);
        await link.QueryAsync(PadCommand.CONNECT, [], ct);
        try
        {
            var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
            return await work(link, info);
        }
        finally
        {
            await link.RequestAsync(PadCommand.DISCONNECT, [], CancellationToken.None);
        }
    }
}