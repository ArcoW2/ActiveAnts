using System.Runtime.InteropServices;
using Timer = System.Windows.Forms.Timer;

namespace ActiveAnts;

/// <summary>
/// Tracks the window to outline through WinEvent hooks: foreground changes switch it once the
/// foreground has been stable for switchDelayMs, moves and resizes hide the border until the
/// window has been still for settleMs. Callbacks arrive on the UI thread (WINEVENT_OUTOFCONTEXT),
/// so no locking.
/// </summary>
internal sealed class WindowTracker : IDisposable
{
    private readonly Native.WinEventProc foregroundProc;    // held so the GC never collects them
    private readonly Native.WinEventProc locationProc;
    private readonly Func<nint, bool> isIgnored;
    private readonly Timer settleTimer = new();
    private readonly Timer foregroundTimer = new();
    private nint foregroundHook;
    private nint locationHook;
    private nint pending;                                   // next Current, once switchDelayMs has passed

    /// <param name="isIgnored">Windows that never become <see cref="Current"/>: own strips, popups.</param>
    public WindowTracker(Func<nint, bool> isIgnored, int settleMs, int switchDelayMs)
    {
        this.isIgnored = isIgnored;
        foregroundProc = OnForeground;
        locationProc = OnLocation;
        SettleMs = settleMs;
        SwitchDelayMs = switchDelayMs;
        settleTimer.Tick += (_, _) => Settle();
        foregroundTimer.Tick += (_, _) => Switch();
    }

    public event Action? RedrawRequested;
    public event Action? HideRequested;

    public nint Current { get; set; }
    public bool Dragging { get; private set; }
    public bool HooksValid => foregroundHook != 0 && locationHook != 0;

    public int SettleMs
    {
        set => settleTimer.Interval = Math.Max(1, value);
    }

    public int SwitchDelayMs
    {
        set => foregroundTimer.Interval = Math.Max(1, value);
    }

    public bool Hook()
    {
        const uint flags = Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS;
        foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, 0,
                                                Marshal.GetFunctionPointerForDelegate(foregroundProc), 0, 0, flags);
        locationHook = Native.SetWinEventHook(Native.EVENT_OBJECT_LOCATIONCHANGE, Native.EVENT_OBJECT_LOCATIONCHANGE, 0,
                                              Marshal.GetFunctionPointerForDelegate(locationProc), 0, 0, flags);
        return HooksValid;
    }

    public void Unhook()
    {
        if (foregroundHook != 0)
            Native.UnhookWinEvent(foregroundHook);
        if (locationHook != 0)
            Native.UnhookWinEvent(locationHook);
        foregroundHook = locationHook = 0;
    }

    /// <summary>Clears drag state and cancels a pending settle.</summary>
    public void Reset()
    {
        Dragging = false;
        settleTimer.Stop();
    }

    /// <summary>
    /// Safety net: switch to the true foreground window if a hook event was missed; otherwise
    /// refresh the geometry of the current window.
    /// </summary>
    public void SyncForeground()
    {
        try
        {
            nint fg = Native.GetForegroundWindow();
            if (fg != 0 && fg != Current && !isIgnored(fg))
            {
                if (fg != pending)
                    Schedule(fg);
            }
            else if (!Dragging)
            {
                RedrawRequested?.Invoke();
            }
        }
        catch (Exception e)
        {
            Log.Write("SyncForeground error: " + e.Message);
        }
    }

    private void OnForeground(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time)
    {
        try
        {
            if (idObject != 0)
                return;
            // Re-query: during Alt-Tab the hook hwnd may briefly be the task switcher.
            nint fg = Native.GetForegroundWindow();
            if (fg == 0 || isIgnored(fg))
            {
                if (hwnd != 0 && !isIgnored(hwnd) && Native.IsWindow(hwnd))
                    fg = hwnd;
                else
                    return;
            }
            Schedule(fg);
        }
        catch (Exception e)
        {
            Log.Write("OnForeground error: " + e.Message);
        }
    }

    /// <summary>
    /// Restarts the switch delay on every change: a window that holds the foreground only briefly
    /// (a flashing button or splash) never gets the border, and the target is fully restored and
    /// positioned before it is measured. The border stays on Current meanwhile.
    /// </summary>
    private void Schedule(nint hwnd)
    {
        pending = hwnd;
        foregroundTimer.Stop();
        foregroundTimer.Start();
    }

    private void Switch()
    {
        foregroundTimer.Stop();
        nint next = pending;
        pending = 0;
        if (next == 0 || !Native.IsWindow(next))
            return;
        Current = next;
        Reset();
        RedrawRequested?.Invoke();
    }

    private void OnLocation(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time)
    {
        try
        {
            if (idObject != 0 || hwnd != Current)
                return;
            if (!Dragging)
            {
                Dragging = true;
                HideRequested?.Invoke();
            }
            // Reset on every event: Settle runs once movement has stopped for settleMs.
            settleTimer.Stop();
            settleTimer.Start();
        }
        catch (Exception e)
        {
            Log.Write("OnLocation error: " + e.Message);
        }
    }

    private void Settle()
    {
        settleTimer.Stop();
        Dragging = false;
        RedrawRequested?.Invoke();
    }

    public void Dispose()
    {
        Unhook();
        settleTimer.Dispose();
        foregroundTimer.Dispose();
    }
}
