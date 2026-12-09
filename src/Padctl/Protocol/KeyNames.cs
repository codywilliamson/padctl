namespace Padctl.Protocol;

// the pad stores windows virtual-key codes, plus four codes the vendor app invented for the right-hand modifiers
static class KeyNames
{
    static readonly Dictionary<string, byte> Codes = Build();
    static readonly Dictionary<byte, string> Names = Codes.ToDictionary(pair => pair.Value, pair => pair.Key);

    public static bool TryCode(string name, out byte code) => Codes.TryGetValue(name.ToLowerInvariant(), out code);

    public static bool TryName(byte code, out string name) => Names.TryGetValue(code, out name!);

    static Dictionary<string, byte> Build()
    {
        var codes = new Dictionary<string, byte>
        {
            ["backspace"] = 8, ["tab"] = 9, ["enter"] = 13, ["shift"] = 16, ["ctrl"] = 17, ["alt"] = 18,
            ["pause"] = 19, ["capslock"] = 20, ["rshift"] = 21, ["rctrl"] = 22, ["ralt"] = 23, ["numenter"] = 24,
            ["esc"] = 27, ["space"] = 32, ["pageup"] = 33, ["pagedown"] = 34, ["end"] = 35, ["home"] = 36,
            ["left"] = 37, ["up"] = 38, ["right"] = 39, ["down"] = 40, ["printscreen"] = 44, ["insert"] = 45,
            ["delete"] = 46, ["win"] = 91, ["rwin"] = 92, ["menu"] = 93,
            ["num*"] = 106, ["num+"] = 107, ["num-"] = 109, ["num."] = 110, ["num/"] = 111,
            ["numlock"] = 144, ["scrolllock"] = 145,
            [";"] = 186, ["="] = 187, [","] = 188, ["-"] = 189, ["."] = 190, ["/"] = 191, ["`"] = 192,
            ["["] = 219, ["\\"] = 220, ["]"] = 221, ["'"] = 222,
        };
        for (var letter = 'a'; letter <= 'z'; letter++)
        {
            codes[letter.ToString()] = (byte)char.ToUpperInvariant(letter);
        }

        for (var digit = 0; digit <= 9; digit++)
        {
            codes[$"{digit}"] = (byte)('0' + digit);
            codes[$"num{digit}"] = (byte)(96 + digit);
        }

        for (var function = 1; function <= 12; function++)
        {
            codes[$"f{function}"] = (byte)(111 + function);
        }

        return codes;
    }
}
