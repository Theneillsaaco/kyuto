using System.Runtime.InteropServices;

namespace Kyuto.Audio.Mpv;

/// <summary>
/// libmpv P/Invoke declarations (the marshalling is generated at compile time) and the resolver that finds the shared
/// library. Nothing else calls native code.
/// </summary>
internal static partial class Native
{
    private const string Lib = "mpv";

    [StructLayout(LayoutKind.Sequential)]
    public struct MpvEvent { public int Id; public int Error; public ulong ReplyUserdata; public IntPtr Data; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MpvEndFile { public int Reason; public int Error; public long PlaylistEntryId; public long PlaylistInsertId; public int PlaylistInsertNumEntries; }

    [LibraryImport(Lib)] public static partial IntPtr mpv_create();
    [LibraryImport(Lib)] public static partial int mpv_initialize(IntPtr h);
    [LibraryImport(Lib)] public static partial void mpv_terminate_destroy(IntPtr h);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_set_option_string(IntPtr h, string name, string data);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_set_property_string(IntPtr h, string name, string data);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr mpv_get_property_string(IntPtr h, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_get_property(IntPtr h, string name, int format, out double data);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_get_property(IntPtr h, string name, int format, out int data);
    [LibraryImport(Lib)] public static partial void mpv_free(IntPtr data);
    /// <summary>The last argument must be null: it is how mpv finds the end of the array.</summary>
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int mpv_command(IntPtr h, string?[] args);
    [LibraryImport(Lib)] public static partial IntPtr mpv_wait_event(IntPtr h, double timeout);
    [LibraryImport(Lib)] public static partial IntPtr mpv_error_string(int error);
    [LibraryImport("libc", StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr setlocale(int category, string locale);

    // Runs before the first native call (the type has an explicit static constructor).
    static Native() =>
        NativeLibrary.SetDllImportResolver(typeof(Native).Assembly, (name, asm, path) =>
        {
            if (name != Lib)
                return IntPtr.Zero;

            foreach (var candidate in (ReadOnlySpan<string>)["libmpv.so.2", "libmpv.so.1", "libmpv.so"])
                if (NativeLibrary.TryLoad(candidate, asm, path, out var handle))
                    return handle;

            return IntPtr.Zero;
        });
}
