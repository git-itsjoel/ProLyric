using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ProLyric.Services;

/// <summary>
/// Applies dark/pitch-black Windows DWM title bar, border, and caption button theming
/// regardless of the user's Windows light/dark device theme.
/// </summary>
public static class WindowThemeHelper
{
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    /// <summary>
    /// Converts RGB bytes into a Win32 COLORREF (0x00BBGGRR).
    /// </summary>
    public static int ToColorRef(byte r, byte g, byte b) => r | (g << 8) | (b << 16);

    /// <summary>
    /// Attaches pitch-black title bar theming to the window as soon as its HWND is initialized.
    /// </summary>
    public static void Attach(Window window)
    {
        if (!OperatingSystem.IsWindows())
            return;

        if (new WindowInteropHelper(window).Handle != IntPtr.Zero)
        {
            ApplyPitchBlackTitleBar(window);
            return;
        }

        window.SourceInitialized += OnWindowSourceInitialized;
    }

    private static void OnWindowSourceInitialized(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            window.SourceInitialized -= OnWindowSourceInitialized;
            ApplyPitchBlackTitleBar(window);
        }
    }

    /// <summary>
    /// Applies ProLyric's pitch-black caption bar, white title text, and dark border to the window.
    /// Safe no-op on Windows versions that do not support individual DWM attributes.
    /// </summary>
    public static void ApplyPitchBlackTitleBar(Window window)
    {
        if (!OperatingSystem.IsWindows())
            return;

        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        ApplyPitchBlackTitleBar(hwnd);
    }

    public static void ApplyPitchBlackTitleBar(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows())
            return;

        try
        {
            int useDark = 1;
            int hr = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int));
            if (hr != 0)
            {
                DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeBefore20H1, ref useDark, sizeof(int));
            }

            // Pitch black caption/title bar & close/min/max button area (#000000)
            int captionColor = ToColorRef(0x00, 0x00, 0x00);
            DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref captionColor, sizeof(int));

            // Crisp white title bar text (#FFFFFF)
            int textColor = ToColorRef(0xFF, 0xFF, 0xFF);
            DwmSetWindowAttribute(hwnd, DwmwaTextColor, ref textColor, sizeof(int));

            // Subtle dark outer border (#1C1C1C) and Windows 11 rounded corners
            int borderColor = ToColorRef(0x1C, 0x1C, 0x1C);
            DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref borderColor, sizeof(int));

            int cornerPref = DwmwcpRound;
            DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref cornerPref, sizeof(int));
        }
        catch
        {
            // Ignore on unsupported OS / headless environments
        }
    }
}
