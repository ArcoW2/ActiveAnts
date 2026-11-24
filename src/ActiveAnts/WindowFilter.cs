namespace ActiveAnts;

/// <summary>
/// Which foreground windows get no border of their own. Popups (menus, dropdowns) are ignored,
/// so the border stays on the window that opened them. Windows of excluded programs hide the
/// border. Everything else, shell surfaces included, gets the border.
/// </summary>
internal static class WindowFilter
{
    private const string MenuClass = "#32768";      // Win32 menu

    // Shell surfaces with the style of a popup that still get the border like any window.
    private static readonly HashSet<string> ShellClasses = new(StringComparer.Ordinal)
    {
        "Shell_TrayWnd",                    // taskbar
        "Shell_SecondaryTrayWnd",           // taskbar on other monitors
        "Windows.UI.Core.CoreWindow",       // Start, Search, Action Center
        "XamlExplorerHostIslandWindow",     // Alt-Tab, Task View
        "TopLevelWindowForOverflowXamlIsland",  // tray overflow
        "NotifyIconOverflowWindow",
    };

    /// <summary>
    /// A Win32 menu, or an owned or tool popup without a caption: context menus, dropdowns.
    /// Unowned captionless popups (frameless main windows, splash screens) still get the border.
    /// Shell surfaces are never popups, though the taskbar has the style of one.
    /// </summary>
    public static bool IsPopup(int style, int exStyle, bool owned, string className)
    {
        if (className == MenuClass)
            return true;
        if (IsShell(className))
            return false;
        bool popup = (style & Native.WS_POPUP) != 0;
        bool caption = (style & Native.WS_CAPTION) == Native.WS_CAPTION;
        bool tool = (exStyle & Native.WS_EX_TOOLWINDOW) != 0;
        return popup && !caption && (owned || tool);
    }

    public static bool IsPopup(nint hwnd) =>
        IsPopup((int)Native.GetWindowLongPtr(hwnd, Native.GWL_STYLE),
                (int)Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE),
                Native.GetWindow(hwnd, Native.GW_OWNER) != 0,
                ClassName(hwnd));

    /// <summary>Taskbar, Start, Search, Alt-Tab, tray overflow.</summary>
    public static bool IsShell(string className) => ShellClasses.Contains(className);

    /// <summary>Program names separated by ';' or ',', trimmed, duplicates removed, joined with "; ".</summary>
    public static string NormalizeList(string text) =>
        string.Join("; ", text.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                              .Distinct(StringComparer.OrdinalIgnoreCase));

    /// <summary>An entry matches the exe file name with or without ".exe", ignoring case.</summary>
    public static bool IsExcluded(string exeName, string list)
    {
        if (exeName.Length == 0)
            return false;
        string bare = Path.GetFileNameWithoutExtension(exeName);
        foreach (string entry in list.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (entry.Equals(exeName, StringComparison.OrdinalIgnoreCase) || entry.Equals(bare, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    public static unsafe string ClassName(nint hwnd)
    {
        char* buffer = stackalloc char[256];
        int length = Native.GetClassName(hwnd, buffer, 256);
        return length > 0 ? new string(buffer, 0, length) : "";
    }

    /// <summary>File name of the window's exe, or "" when the process cannot be queried.</summary>
    public static unsafe string ExeName(nint hwnd)
    {
        Native.GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == 0)
            return "";
        nint process = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (process == 0)
            return "";
        try
        {
            char* buffer = stackalloc char[1024];
            uint size = 1024;
            return Native.QueryFullProcessImageName(process, 0, buffer, ref size)
                ? Path.GetFileName(new string(buffer, 0, (int)size))
                : "";
        }
        finally
        {
            Native.CloseHandle(process);
        }
    }
}
