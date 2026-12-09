namespace Padctl.Device;

readonly record struct HidInterface(string Path, ushort UsagePage, ushort Usage, int InputLength, int OutputLength);

static class HidInterfaces
{
    // every present hid interface whose device path carries this vid and pid
    public static List<HidInterface> Find(ushort vendorId, ushort productId)
    {
        var marker = $"vid_{vendorId:x4}&pid_{productId:x4}";
        var found = new List<HidInterface>();
        foreach (var path in PresentPaths())
        {
            if (path.Contains(marker, StringComparison.OrdinalIgnoreCase) && Describe(path) is { } described)
            {
                found.Add(described);
            }
        }

        return found;
    }

    static unsafe List<string> PresentPaths()
    {
        HidNative.HidD_GetHidGuid(out var hidClass);
        var paths = new List<string>();
        if (HidNative.GetInterfaceListSize(out var length, in hidClass, null, HidNative.INTERFACE_LIST_PRESENT) != 0 || length <= 1)
        {
            return paths;
        }

        var buffer = new char[length];
        fixed (char* pointer = buffer)
        {
            if (HidNative.GetInterfaceList(in hidClass, null, pointer, length, HidNative.INTERFACE_LIST_PRESENT) != 0)
            {
                return paths;
            }
        }

        // a double-null terminated list of null-terminated strings
        foreach (var range in buffer.AsSpan().Split('\0'))
        {
            if (!range.Equals(default) && buffer.AsSpan(range).Length > 0)
            {
                paths.Add(new string(buffer.AsSpan(range)));
            }
        }

        return paths;
    }

    static unsafe HidInterface? Describe(string path)
    {
        // access 0 reads the descriptor without opening the device for io
        using var handle = HidNative.CreateFile(path, 0, HidNative.FILE_SHARE_READ_WRITE, 0, HidNative.OPEN_EXISTING, 0, 0);
        if (handle.IsInvalid || !HidNative.HidD_GetPreparsedData(handle, out var preparsed))
        {
            return null;
        }

        try
        {
            var caps = stackalloc ushort[HidNative.CAPS_FIELD_COUNT];
            return HidNative.HidP_GetCaps(preparsed, caps) == HidNative.HIDP_STATUS_SUCCESS
                ? new HidInterface(path, caps[1], caps[0], caps[2], caps[3])
                : null;
        }
        finally
        {
            HidNative.HidD_FreePreparsedData(preparsed);
        }
    }
}
