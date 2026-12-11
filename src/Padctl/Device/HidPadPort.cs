using Padctl.Shared;

namespace Padctl.Device;

// finds the keypad's vendor interfaces among the hid devices that are plugged in
sealed class HidPadPort : IPadPort
{
    public const string PLUG_IN_HINT = "fix: plug in the Vaydeer 9-key keypad (usb 0483:5752)";

    public IPadChannel Open(ushort usage)
    {
        var interfaces = HidInterfaces.Find(PadLink.VENDOR_ID, PadLink.PRODUCT_ID);
        foreach (var candidate in interfaces)
        {
            if (candidate.UsagePage == PadLink.VENDOR_USAGE_PAGE && candidate.Usage == usage)
            {
                return HidChannel.Open(candidate);
            }
        }

        throw PadctlException.NoDevice(
            interfaces.Count == 0 ? "keypad not found" : $"keypad found but vendor interface {usage} is missing",
            PLUG_IN_HINT);
    }
}
