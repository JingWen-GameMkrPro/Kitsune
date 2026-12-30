using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Kitsune.App.Helpers;

public static class WindowBackdropHelper
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;
    private const int DwmwaSystemBackdropType = 38;

    // DWMWCP_DONOTROUND = 1 enforces strict 0px sharp rectangular window corners.
    private const int DwmcpDoNotRound = 1;
    // DWMSBT_NONE = 1 disables Mica / Acrylic blur backdrop.
    private const int DwmSbNone = 1;

    // COLORREF format: 0x00BBGGRR
    private const int ColorRefCaption = 0x000A0A0A;       // #0A0A0A
    private const int ColorRefText = 0x00FAFAFA;          // #FAFAFA
    private const int ColorRefStandardBorder = 0x00463F3F; // #3F3F46
    private const int ColorRefDialogBorder = 0x005B5252;   // #52525B

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attr,
        ref int attrValue,
        int attrSize);

    public static void ApplyDarkGlassFrame(Window window, bool isDialog = false)
    {
        window.SourceInitialized += (_, _) =>
        {
            try
            {
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;

                int useDarkMode = 1;
                _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref useDarkMode, sizeof(int));

                int cornerPref = DwmcpDoNotRound;
                _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref cornerPref, sizeof(int));

                int borderColor = isDialog ? ColorRefDialogBorder : ColorRefStandardBorder;
                _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref borderColor, sizeof(int));

                int captionColor = ColorRefCaption;
                _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref captionColor, sizeof(int));

                int textColor = ColorRefText;
                _ = DwmSetWindowAttribute(hwnd, DwmwaTextColor, ref textColor, sizeof(int));

                if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
                {
                    int backdropType = DwmSbNone;
                    _ = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdropType, sizeof(int));
                }
            }
            catch
            {
                // Safely ignore on Windows versions without these DWM attributes.
            }
        };
    }
}
