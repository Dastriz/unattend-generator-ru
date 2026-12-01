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

        int caption = ToColorRef(dark ? 0x12 : 0xF3, dark ? 0x18 : 0xF5, dark ? 0x26 : 0xF9);
        int border = ToColorRef(dark ? 0x2C : 0xE3, dark ? 0x38 : 0xE8, dark ? 0x52 : 0xF1);
        int text = ToColorRef(dark ? 0xE8 : 0x1B, dark ? 0xED : 0x23, dark ? 0xF7 : 0x33);

        _ = DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
        _ = DwmSetWindowAttribute(handle, 34, ref border, sizeof(int));
        _ = DwmSetWindowAttribute(handle, 36, ref text, sizeof(int));
    }

    private static int ToColorRef(int red, int green, int blue) => red | (green << 8) | (blue << 16);
}
