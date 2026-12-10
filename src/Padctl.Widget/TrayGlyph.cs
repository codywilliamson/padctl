using Microsoft.UI.Reactor;

namespace Padctl.Widget;

// the tray icon is drawn here so the exe needs no icon file beside it
static class TrayGlyph
{
    const int SIZE = 32;
    const int KEYS_PER_SIDE = 3;
    const int KEY = 8;
    const int GAP = 2;
    const int EDGE = (SIZE - (KEYS_PER_SIDE * KEY) - ((KEYS_PER_SIDE - 1) * GAP)) / 2;
    const int BYTES_PER_PIXEL = 4;
    const byte OPAQUE = 255;
    const byte WHITE = 255;
    const byte ACCENT_RED = 96;
    const byte ACCENT_GREEN = 205;
    const byte ACCENT_BLUE = 255;

    // nine white keycaps, the top left one tinted
    public static WindowIcon Create()
    {
        var pixels = new byte[SIZE * SIZE * BYTES_PER_PIXEL];
        for (var row = 0; row < KEYS_PER_SIDE; row++)
        {
            for (var column = 0; column < KEYS_PER_SIDE; column++)
            {
                var tinted = row == 0 && column == 0;
                Fill(pixels, EDGE + (column * (KEY + GAP)), EDGE + (row * (KEY + GAP)),
                    tinted ? ACCENT_RED : WHITE, tinted ? ACCENT_GREEN : WHITE, tinted ? ACCENT_BLUE : WHITE);
            }
        }

        return WindowIcon.FromRgba(pixels, SIZE, SIZE);
    }

    static void Fill(byte[] pixels, int left, int top, byte red, byte green, byte blue)
    {
        for (var y = top; y < top + KEY; y++)
        {
            for (var x = left; x < left + KEY; x++)
            {
                var at = ((y * SIZE) + x) * BYTES_PER_PIXEL;
                pixels[at] = red;
                pixels[at + 1] = green;
                pixels[at + 2] = blue;
                pixels[at + 3] = OPAQUE;
            }
        }
    }
}
