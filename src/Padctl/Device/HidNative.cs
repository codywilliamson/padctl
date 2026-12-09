using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Padctl.Device;

static partial class HidNative
{
    public const uint GENERIC_READ = 0x80000000;
    public const uint GENERIC_WRITE = 0x40000000;
    public const uint FILE_SHARE_READ_WRITE = 0x3;
    public const uint OPEN_EXISTING = 3;
    public const uint FILE_FLAG_OVERLAPPED = 0x40000000;
    public const uint INTERFACE_LIST_PRESENT = 0;
    public const int HIDP_STATUS_SUCCESS = 0x00110000;

    // HIDP_CAPS is 32 ushorts: usage, usage page, input, output and feature report lengths, then counts we don't read
    public const int CAPS_FIELD_COUNT = 32;

    [LibraryImport("kernel32", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [LibraryImport("hid")]
    public static partial void HidD_GetHidGuid(out Guid guid);

    [LibraryImport("hid")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool HidD_GetPreparsedData(SafeFileHandle device, out nint data);

    [LibraryImport("hid")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool HidD_FreePreparsedData(nint data);

    [LibraryImport("hid")]
    public static unsafe partial int HidP_GetCaps(nint data, ushort* caps);

    [LibraryImport("cfgmgr32", EntryPoint = "CM_Get_Device_Interface_List_SizeW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int GetInterfaceListSize(out uint length, in Guid interfaceClass, string? deviceId, uint flags);

    [LibraryImport("cfgmgr32", EntryPoint = "CM_Get_Device_Interface_ListW", StringMarshalling = StringMarshalling.Utf16)]
    public static unsafe partial int GetInterfaceList(in Guid interfaceClass, string? deviceId, char* buffer, uint length, uint flags);
}
