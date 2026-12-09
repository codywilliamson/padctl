using System.Reflection;
using System.Text;
using Padctl.Cli;

Console.OutputEncoding = new UTF8Encoding(false);
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    // second ctrl+c: let it die
    if (cts.IsCancellationRequested)
    {
        return;
    }

    e.Cancel = true;
    cts.Cancel();
};

var version = typeof(PadctlApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
return (int)await new PadctlApp(version).RunAsync(args, cts.Token);
