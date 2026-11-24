# ActiveAnts

Draws an animated "marching ants" dashed border around the active window on Windows 10/11.
C# replacement for the AutoHotkey app ActiveWindowDashedBorder.

## What it does

Click-through, always-on-top strip windows draw a dashed, animated rectangle on the visible frame
edge of whichever window has focus. The border follows window switches, hides while a window is
moved or resized, and returns once it is still. Minimised and full-screen windows are skipped.

## Usage

Run `ActiveAnts.exe`. No installer; copy it anywhere. A tray icon appears:

| Option | Action |
|--------|--------|
| Config... | Open the settings window (also on double-click) |
| About... | Version, author, project and Ko-fi links, license |
| Reload | Restart the app |
| Exit | Stop the app |

## Configuration

Settings live in an INI next to the exe, named after it: `ActiveAnts.exe` uses `ActiveAnts.ini`.
The file is created on the first Save in Config. Values are pixels at 100% scaling; on other
monitors they scale with that monitor's DPI.

| Section | Key | Default | Minimum | Description |
|---|---|---|---|---|
| Style | `borderColor` | `0xFFFFFF00` | | ARGB hex |
| Style | `topWidth` `rightWidth` `bottomWidth` `leftWidth` | `4` | 0 | Stroke width per edge, at most `10`; `0` hides that edge. Missing keys take the AHK key `borderWidth` if present |
| Style | `dashLen` | `8` | 1 | Dash length |
| Style | `gapLen` | `32` | 1 | Gap between dashes |
| Anim | `animStep` | `2` | 0 | Pixels the pattern advances per `animMs` |
| Anim | `animMs` | `40` | 10 | Animation frame interval (ms); frames land on display refreshes, so the real interval is the first refresh at or after it (50 ms at 60 Hz) |
| Anim | `settleMs` | `120` | 0 | Delay after a window stops moving before redrawing (ms) |
| Anim | `syncForegroundMs` | `500` | 100 | Fallback interval to resync the active window (ms) |
| Anim | `switchDelayMs` | `30` | 0 | Time the foreground must stay on a new window before the border moves to it (ms); raise it when windows that flash up briefly drag the border along |
| Anim | `clockwise` | `0` | | `1` walks the ants clockwise; `0` counterclockwise, as the AHK version |
| Debug | `enabled` | `0` | | `1` writes `ants-debug.log` next to the exe |
| Exclude | `menus` | `1` | | `1`: menus and dropdowns get no border, it stays on the window that opened them; `0` frames them like any window |
| Exclude | `processes` | (empty) | | Programs that get no border, by exe name, separated by `;`: `mstsc.exe; vlc` (`.exe` optional, case ignored) |

A missing, invalid or out-of-range value falls back to its default.

With `menus=1`, menus and dropdowns get no border. Everything else gets the border unless its
program is in `processes`, shell surfaces (taskbar, Start, Search) included. With debug logging on, each framed window is logged with its exe
and window class, which shows what to add to `processes`. Store apps all run under
`ApplicationFrameHost.exe`, so they cannot be excluded one by one.

**Run at Windows startup** in Config writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`,
value `MarchingAnts` (no admin needed).

## Switching from the AHK version

ActiveAnts shares the AHK app's single-instance mutex and startup value, so only one of them runs.

1. Exit ActiveWindowDashedBorder.
2. Optionally copy `marching-ants.ini` next to `ActiveAnts.exe` as `ActiveAnts.ini`.
3. Start `ActiveAnts.exe`, open Config, tick **Run at Windows startup**. That replaces the AHK entry.

## Building

Requires the .NET 10 SDK.

```
dotnet test
dotnet publish src/ActiveAnts -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

Output: `publish/ActiveAnts.exe`.

## Technical notes

- Per-Monitor V2 DPI aware via the manifest; all geometry in physical pixels. A window spanning
  monitors with different scaling gets its border split at the boundary, each part scaled to its
  monitor.
- Four thin layered strip windows instead of one window-sized overlay: per-frame pixel work scales
  with the perimeter, not the area.
- GDI+ draws into cached premultiplied-ARGB DIB sections; `UpdateLayeredWindow` pushes them.
  Each strip draws only the part of the border path that crosses it. Dashes are filled
  rectangles computed per edge, so each edge can have its own width; edges run to the outer
  corner, giving a square corner where a thick edge meets a thin one. Geometry is recomputed on
  events, not per animation frame.
- Frames are paced on the compositor clock (`DCompositionWaitForCompositorClock`, Windows 11;
  `DwmFlush` on Windows 10), not a timer: evenly spaced, whatever the refresh rate of each
  screen, and no CPU while waiting. The animation stops entirely while the border is hidden.
- `SetWinEventHook` for foreground and location changes; hooks are re-registered after
  sleep/hibernate resume. Display changes refresh the geometry without a restart.
- A watchdog every 4 seconds recovers from frozen timers, dead hooks or lost overlay windows.

## License

MIT; see [LICENSE](LICENSE).

## Author

Arco Witter
