Exclusions and a switch delay: keep the border off menus and chosen programs, and stop it jumping to windows that flash up briefly.

For the full feature overview, see the [1.0.0 release](https://github.com/ArcoW2/ActiveAnts/releases/tag/v1.0.0) or the [README](https://github.com/ArcoW2/ActiveAnts#readme).

## Changes

- **Menus get no border.** Right-click menus and dropdowns no longer get the ants; the border stays on the window that opened them. Config > Exclude > *Menus (border stays on owner)*, on by default; untick it to frame menus like any window. INI: `[Exclude] menus`.
- **Exclude programs.** Config > Exclude > *Programs*: exe names separated by `;`, for example `mstsc.exe; vlc` (`.exe` optional, case ignored). Their windows show no border. INI: `[Exclude] processes`.
- **Switch delay.** Config > Animation > *Switch delay (ms)*: how long a new window must keep the focus before the border moves to it. Raise it (for example to 250) when windows that flash up briefly drag the border along. Default 30, the same delay as before. INI: `[Anim] switchDelayMs`.
- **Debug log** now records the exe and window class of each framed window, to find names for the exclude list.

No changes needed to settings; `ActiveAnts.ini` from 1.0.1 works as-is. The new keys take their defaults until the next Save in Config.

## Install / update

Download `ActiveAnts-1.1.0-win-x64.zip` and extract `ActiveAnts.exe` over the old one (exit Active ants first via the tray menu), or into any folder you can write to. Self-contained: no .NET installation needed.

**Unsigned:** Windows SmartScreen may show "Windows protected your PC" on first start. Click *More info* > *Run anyway*, or tick *Unblock* in the file's Properties first.

## Verify the download

SHA-256 of `ActiveAnts-1.1.0-win-x64.zip`:

```
FF00C4870ED2BE4432F8998CA053DBF76D1F89AFEA1ED1866AEBBA7E7CDAEB46
```

PowerShell: `Get-FileHash .\ActiveAnts-1.1.0-win-x64.zip -Algorithm SHA256`

---

Copyright (c) 2026 Arco Witter. Released under the [MIT License](https://github.com/ArcoW2/ActiveAnts/blob/main/LICENSE).
Like Active ants? [Support me on Ko-fi](https://ko-fi.com/arcowitter).
