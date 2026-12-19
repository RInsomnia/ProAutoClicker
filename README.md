<div align="center">

<img src="assets/icon.png" width="96" alt="Pro Auto Clicker logo">

# Pro Auto Clicker

**The lightest no-install mouse auto clicker for Windows.**
Record your mouse once, then replay it on a schedule.

[**Download**](../../releases/latest) · [فارسی](README.fa.md) · [Report a bug](../../issues/new/choose) · [Changelog](CHANGELOG.md)

![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-blue)
![Size](https://img.shields.io/badge/size-~50%20KB-brightgreen)
![No install](https://img.shields.io/badge/install-none%20(portable)-success)
![License](https://img.shields.io/badge/license-MIT-green)

<img src="docs/screenshot.png" width="720" alt="Pro Auto Clicker main window">

</div>

---

## Features
- **Portable:** one small `.exe`, no installer, no admin rights.
- **Record mouse actions:** movement, left/right/middle clicks, drags and scrolling with exact timing.
- **Schedule:** repeat every N hundredths of a second, seconds, minutes or hours; align runs to the system clock; or start at a chosen time.
- **Stop conditions:** stop after a number of repeats and/or after a time limit.
- **Emergency stop key:** configurable (default `Shift+F1`), works even while the mouse is moving.
- **Save / load** patterns as `.acp` files. Adjustable playback speed. Minimizes itself while working.

## Download and run
1. Open [**Releases**](../../releases/latest) and download `ProAutoClicker-v1.0.0.exe`.
2. Double-click it. Nothing to install.

> Windows SmartScreen may warn because the file is not code-signed: click **More info → Run anyway**.

## How to use
1. **Record** (or **F9**): click and move the way you want, then press **F9** again.
2. **Play once** (**F7**) to test.
3. Set **Repeat every** and **Stop condition**.
4. Press **START SCHEDULE** (**F6**). Press **F6** or your emergency stop key to stop.

| Key | Action |
|---|---|
| F9 | Start / stop recording |
| F7 | Play once |
| F6 | Start / stop schedule |
| Shift+F1 (configurable) | Emergency stop |

## Troubleshooting
- **Does not open:** check `%TEMP%\ProAutoClicker_error.txt`; right-click the exe → Properties → **Unblock**.
- **Antivirus warning:** tools that simulate input are sometimes flagged by mistake. Add an exclusion or build from source.
- **Doesn't click inside some programs:** run it as administrator.
- **Clicks land in the wrong place:** keep the same window positions and screen resolution as when you recorded.

## Build from source
```bat
build.bat
```
Output: `dist\ProAutoClicker.exe` (uses the C# compiler that ships with Windows).

## Roadmap
Keyboard recording, live progress overlay and a redesigned interface are coming in **v1.1.0**.

## License
[MIT](LICENSE)
