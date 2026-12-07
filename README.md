# Hedgehog Desktop

A small pixel-style hedgehog that walks, slides, spins and plays in the snow on your Windows desktop.

> **All code of this program was written by AI.** The author set the tasks and tested it.

![Hedgehog Desktop](hedgehog-preview.png)

## Download

Download [**HedgehogDesktop-Windows-English.zip**](https://github.com/drago139/HedgehogDesktop/releases/latest/download/HedgehogDesktop-Windows-English.zip), extract it to a writable folder, and run **HedgehogDesktop.exe**.

Windows 10/11 with .NET Framework 4.8. No installer, Python, external video player or internet connection required.

## Features

- Multiple independently moving hedgehogs managed from one tray icon, sharing one UI timer and a bounded 64 MiB / 512-entry prepared-frame cache.
- English menus, tooltips and error messages.
- Throw in any screen direction: clean 3D voxel 360° spread-leg spin, spin speed proportional to throw strength, screen-edge rebounds and gradual stopping.
- Secret code menu (**Enter secret code...**) unlocking blocky Minecraft-style voxel hats (with put-on / take-off animations and 360° throw spins) and an interactive click-through winter snow blanket that hedgehogs physically trample and plow through.
- Circular mouse pickup area, including transparent gaps inside the circle.
- Three sizes, three walking speeds, entire-screen or bottom-edge walking, and monitor switching.
- Embedded 75-frame walking, 78-frame 3D voxel throw spin, and 406 hat frames (320×270).

## Controls

| Action | Control |
| --- | --- |
| Move | Hold left mouse button and drag |
| Throw | Drag quickly and release (stronger flick = faster spin) |
| Catch | Grab a sliding hedgehog |
| Place gently | Drag slowly, or stop moving before releasing |
| Pause / resume | Double-click a hedgehog |
| Add, size, speed, walking area, secret code, remove | Right-click a hedgehog |
| Add another | Launch the EXE again, or double-click its tray icon |
| Exit | Right-click and choose **Remove all hedgehogs** |

Preferences (size, speed, walking area and active hat) are saved to `settings.xml` next to the EXE. Keep that file when updating. Each fresh session starts with one hedgehog.

## Source

[**HedgehogDesktop-Source.zip**](https://github.com/drago139/HedgehogDesktop/releases/latest/download/HedgehogDesktop-Source.zip) contains the C# sources, build script, animation resources and 10 automated test suites. Extract it, then run `powershell -ExecutionPolicy Bypass -File .\Build.ps1` on Windows with .NET Framework 4.8. The build runs all tests before producing `App/HedgehogDesktop.exe`.

## Notes

- Circular pickup is a mouse hit area; pets do not collide with one another.
- Motion is in the screen's X/Y plane; there is no height/Z simulation.
- The winter snow overlay is click-through (`WS_EX_TRANSPARENT` / `WS_EX_NOACTIVATE`), active only in winter hat mode, and melts away cleanly when switched off.
- Multi-monitor hardware switching and very high pet counts (e.g. 800+ layered windows) remain subject to Windows DWM layered-window limits; isolated measurements showed ~25 animation updates/s at 100 pets.
- This release is not code-signed.

## Artwork

Character reference and sheriff hat reference supplied by the project owner. The 360° throw animation and blocky voxel Santa hat are rendered from a clean 3D voxel model matching the original character proportions and palette, with nearest-neighbor scaling. This project is not affiliated with Google, Mojang or Microsoft.
