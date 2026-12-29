using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace StreemDask.Services;

public static class WindowTheme
{
    private const int ImmersiveDarkMode = 20;
    private const int LegacyImmersiveDarkMode = 19;
    private const int CaptionColor = 35;
    private const int TextColor = 36;
    private const int BorderColor = 34;
    private const int Zinc950 = 0x000B0909; // COLORREF uses the RGB byte order in reverse.
    private const int Zinc50 = 0x00F5F4F4;

    public static void ApplyDarkTitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;

        SetAttribute(handle, ImmersiveDarkMode, 1);
        SetAttribute(handle, LegacyImmersiveDarkMode, 1);
        SetAttribute(handle, CaptionColor, Zinc950);
        SetAttribute(handle, BorderColor, Zinc950);
        SetAttribute(handle, TextColor, Zinc50);
    }

    private static void SetAttribute(IntPtr handle, int attribute, int value)
    {
        try
        {
            _ = DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int));
        }
        catch (DllNotFoundException)
        {
            // Keep the standard Windows title bar if Desktop Window Manager is unavailable.
        }
        catch (EntryPointNotFoundException)
        {
            // Older Windows versions do not expose this API.
        }
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
}
