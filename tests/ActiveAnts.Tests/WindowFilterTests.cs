namespace ActiveAnts.Tests;

public sealed class WindowFilterTests
{
    private const int Popup = Native.WS_POPUP;
    private const int Caption = Native.WS_CAPTION;
    private const int Tool = Native.WS_EX_TOOLWINDOW;

    [Theory]
    [InlineData(Popup, 0, true, true)]              // owned context menu or dropdown
    [InlineData(Popup, Tool, false, true)]          // unowned tool popup (Chromium, Office menus)
    [InlineData(Popup, 0, false, false)]            // frameless main window, splash screen
    [InlineData(Popup | Caption, 0, true, false)]   // owned dialog
    [InlineData(Caption, Tool, true, false)]        // floating tool palette with a caption
    [InlineData(Caption, 0, false, false)]          // normal top-level window
    public void Popup_by_style(int style, int exStyle, bool owned, bool expected) =>
        Assert.Equal(expected, WindowFilter.IsPopup(style, exStyle, owned, "AppWindow"));

    [Theory]
    [InlineData("#32768")]
    [InlineData("Shell_TrayWnd")]
    [InlineData("Windows.UI.Core.CoreWindow")]
    public void Popup_by_shell_class_regardless_of_style(string className) =>
        Assert.True(WindowFilter.IsPopup(Caption, 0, false, className));

    [Theory]
    [InlineData("mstsc.exe", "mstsc.exe", true)]
    [InlineData("MSTSC.EXE", "vlc.exe; mstsc.exe", true)]
    [InlineData("mstsc.exe", "mstsc", true)]
    [InlineData("mstsc.exe", " vlc.exe , MsTsc ", true)]
    [InlineData("mstsc.exe", "msts", false)]
    [InlineData("mstsc.exe", "", false)]
    [InlineData("", "mstsc.exe", false)]
    public void Excluded_by_exe_name(string exe, string list, bool expected) =>
        Assert.Equal(expected, WindowFilter.IsExcluded(exe, list));

    [Theory]
    [InlineData("", "")]
    [InlineData(" a.exe ;b.exe,, c.exe ;", "a.exe; b.exe; c.exe")]
    [InlineData("a.exe; A.EXE", "a.exe")]
    public void List_normalized(string text, string expected) =>
        Assert.Equal(expected, WindowFilter.NormalizeList(text));
}
