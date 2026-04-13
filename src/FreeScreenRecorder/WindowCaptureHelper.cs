using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace FreeScreenRecorder;

internal sealed class WindowCaptureTarget
{
    public nint Handle { get; init; }
    public int ProcessId { get; init; }
    public string ProcessName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public Rectangle Bounds { get; init; }

    public override string ToString() => $"{Title} [{ProcessName}]";
}

internal static class WindowCaptureHelper
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public static List<WindowCaptureTarget> GetCapturableWindows(int excludeProcessId)
    {
        var result = new List<WindowCaptureTarget>();
        IntPtr shellWindow = GetShellWindow();

        EnumWindows((hWnd, _) =>
        {
            try
            {
                if (hWnd == shellWindow || !IsWindowVisible(hWnd) || IsIconic(hWnd))
                    return true;

                int textLength = GetWindowTextLength(hWnd);
                if (textLength <= 0)
                    return true;

                var sb = new StringBuilder(textLength + 1);
                GetWindowText(hWnd, sb, sb.Capacity);
                string title = sb.ToString().Trim();
                if (string.IsNullOrWhiteSpace(title))
                    return true;

                GetWindowThreadProcessId(hWnd, out uint pidRaw);
                int pid = unchecked((int)pidRaw);
                if (pid == excludeProcessId)
                    return true;

                if (!TryGetWindowBounds(hWnd, out var bounds))
                    return true;

                if (bounds.Width < 64 || bounds.Height < 64)
                    return true;

                string processName = "unknown";
                try
                {
                    processName = Process.GetProcessById(pid).ProcessName;
                }
                catch
                {
                    // ignore process resolution errors
                }

                result.Add(new WindowCaptureTarget
                {
                    Handle = hWnd,
                    ProcessId = pid,
                    ProcessName = processName,
                    Title = title,
                    Bounds = bounds
                });
            }
            catch
            {
                // ignore inaccessible windows
            }

            return true;
        }, IntPtr.Zero);

        return result
            .OrderBy(w => w.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(w => w.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool TryGetWindowBounds(nint hwnd, out Rectangle bounds)
    {
        bounds = Rectangle.Empty;
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd))
            return false;

        if (!GetWindowRect(hwnd, out var rect))
            return false;

        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;
        if (width <= 1 || height <= 1)
            return false;

        bounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        return true;
    }
}
