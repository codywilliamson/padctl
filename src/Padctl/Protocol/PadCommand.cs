namespace Padctl.Protocol;

// command bytes from the vendor app's device.js. 0x64 (switch layer) and 0xfc (firmware) are left out until something
// needs them
static class PadCommand
{
    public const byte PRODUCT_INFO = 0x60;
    public const byte SET_KEY = 0x61;
    public const byte READ_KEY = 0x62;
    public const byte LAYER_BEGIN = 0x65;
    public const byte LAYER_END = 0x66;
    public const byte LAYER_NAME = 0x67;
    public const byte KEY_EVENT = 0xfb;
    public const byte CONNECT = 0xfd;
    public const byte DISCONNECT = 0xfe;
}
