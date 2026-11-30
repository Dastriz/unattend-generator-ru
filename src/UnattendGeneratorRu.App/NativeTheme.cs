using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace UnattendGeneratorRu.App;

/// <summary>Тёмный заголовок окна в стиле Windows 11.</summary>
public static class NativeTheme
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    public static void Apply(Window window, bool dark)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        int value = dark ? 1 : 0;
        _ = DwmSetWindowAttribute(handle, 20, ref value, sizeof(int));
        _ = DwmSetWindowAttribute(handle, 19, ref value, sizeof(int));
    }
}
