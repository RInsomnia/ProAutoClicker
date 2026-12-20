<div align="center">

<img src="assets/icon.png" width="96" alt="Pro Auto Clicker logo">

# Pro Auto Clicker

**The lightest no-install mouse + keyboard auto clicker for Windows.**
Record what you do once, then replay it on a schedule.

[**Download**](../../releases/latest) · [فارسی](README.fa.md) · [Report a bug](../../issues/new/choose) · [Changelog](CHANGELOG.md)

![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-blue)
![Size](https://img.shields.io/badge/size-~70%20KB-brightgreen)
![No install](https://img.shields.io/badge/install-none%20(portable)-success)
![License](https://img.shields.io/badge/license-MIT-green)
![Release](https://img.shields.io/github/v/release/RInsomnia/ProAutoClicker)
![Downloads](https://img.shields.io/github/downloads/RInsomnia/ProAutoClicker/total)
![Build](https://img.shields.io/github/actions/workflow/status/RInsomnia/ProAutoClicker/build.yml?label=build)

<img src="docs/screenshot.png" width="760" alt="Pro Auto Clicker main window">

<img src="docs/demo.gif" width="760" alt="Demo: record typing, then run it 5 times with the live counter">

<sub>Demo: record typing in Notepad, then run it 5 times back-to-back with the live counter in the corner.</sub>

</div>

---

## Why Pro Auto Clicker?

- **Tiny and portable.** One ~70 KB `.exe`. No installer, no admin rights, no extra runtimes. It uses the .NET Framework that is already part of Windows 10 / 11.
- **Mouse *and* keyboard.** Record clicks, drags, scrolling, key presses and shortcuts together, with their exact timing.
- **Smart scheduling.** Repeat every *N* hundredths of a second, seconds, minutes or hours, align runs to the system clock, or start at a chosen time.
- **Flexible stop rules.** Stop after a number of repeats, after a time limit, or run until you stop it.
- **Live progress.** A small click-through overlay in a screen corner shows `7 / 40` while it works.
- **Always in control.** A configurable **emergency stop key** works even while the mouse is moving.
- **Private.** No network access, no telemetry, nothing is installed. The source is a few small files you can read.

## Download and run

1. Go to the [**latest release**](../../releases/latest) and download `ProAutoClicker-vX.Y.Z.exe`.
2. Double-click it. That's it, nothing to install.

> **Windows SmartScreen** may say the app is unrecognized because it is not code-signed. Click **More info → Run anyway**.
> **Antivirus** programs sometimes flag any tool that sends mouse and keyboard input. See [Troubleshooting](#troubleshooting). You can also [build it yourself](#build-from-source) in seconds.

## Is it safe?

Pro Auto Clicker simulates mouse and keyboard input. Some malware does the same, so a few antivirus engines may flag any tool like this by mistake. Don't just take our word for it, you can verify everything:

- **Read the code.** The whole program is a few small files in [`src/`](src). It makes no network connections.
- **Build it yourself.** Run `build.bat` (no Visual Studio needed) and compare.
- **Check the hash.** Each release lists the SHA-256 of the exe. In PowerShell:
  ```powershell
  Get-FileHash .\ProAutoClicker-v1.1.0.exe -Algorithm SHA256
  ```
- **Check a public scan.** The v1.1.0 exe on [VirusTotal](https://www.virustotal.com/gui/file/33f8f3418ae4171ae118f26bf4b3772e117eff5c29409cb86d4417316daf0e59): when we scanned it, 2 of 69 engines flagged it (both machine-learning "heuristic" detections) and the rest reported it clean. Results can change over time.

If your antivirus blocks the file, add an exclusion for it or build it from source.

## Quick start

1. **Record.** Press **Record** (or **F9**). The window minimizes. Click, move and type what you want repeated, then press **F9** again.
2. **Test.** Press **Play once** (**F7**) to check the result. Use *Playback speed* to run it faster or slower.
3. **Repeat every.** Choose how often the pattern should run (or switch this card off to run cycles back-to-back).
4. **Stop condition.** Choose when it should stop (or switch it off to run until you stop it).
5. **Start.** Press **START SCHEDULE** (**F6**). Press **F6** again, or your emergency stop key, to stop.

## Interface guide

### 1 · Pattern
| Control | What it does |
|---|---|
| **Record / Stop** (F9) | Records the mouse and/or keyboard with exact timing. |
| **Capture** | Choose *Mouse*, *Keyboard* or both. |
| **Preview** | Shows the recording: dots are clicks (blue = left, orange = right, purple = middle), green bars are key presses. |
| **Play once** (F7) | Replays the pattern one time so you can test it. |
| **Clear / Save / Load** | Patterns are saved as `.acp` files you can reuse later. |
| **Playback speed** | `1.0` = original speed, `2.0` = twice as fast, `0.5` = half speed. |

### 2 · Repeat every
| Control | What it does |
|---|---|
| **Enabled** | When off, the next cycle starts right after the previous one finishes. Combine with a repeat count, e.g. 30 runs back-to-back. |
| **Number + unit** | Hundredths of a second, seconds, minutes or hours. Quick presets: 1 s, 5 s, 30 s, 1 min, 5 min, 1 h. |
| **Align to clock** | Runs on exact clock boundaries. Every 5 min means exactly at :00, :05, :10 ... |
| **Run first cycle immediately** | Runs once as soon as you press Start, then follows the interval. |
| **Start at** | Waits for a clock time (24 h), runs, then repeats. If the time has passed today it waits until tomorrow. |

### 3 · Stop condition
| Control | What it does |
|---|---|
| **Enabled** | When off, it runs until you stop it. |
| **Number of repeats** | Stops after this many runs. |
| **Run for** | Stops after this much time (seconds / minutes / hours), counted from the first run. |

If both are ticked it stops at whichever comes first.

### Status, overlay and tray
- **Next run in** countdown with a progress bar, cycles done (`7 / 40`) and elapsed time.
- **Live progress overlay**: a small always-on-top counter in the corner you choose. It never takes focus and never blocks clicks.
- **Minimize while recording / running** keeps the window out of your way. A **tray icon** lets you show the window, start/stop the schedule or emergency-stop.

### Emergency stop
Pick a key at the bottom of the window (default **Shift+F1**). It stops everything instantly, even while the cursor is being moved. It is only active while the app is recording or running, so it never steals a key from other programs.

## Hotkeys
| Key | Action |
|---|---|
| **F9** | Start / stop recording |
| **F7** | Play the pattern once (press again to stop) |
| **F6** | Start / stop the schedule |
| **Shift+F1** (configurable) | Emergency stop |

## Recipes
- **Click the same spot every 5 minutes, on the clock:** record one click → Repeat every `5 min` + *Align to clock*.
- **Do something 30 times in a row:** Repeat every → switch **off**; Stop condition → *Number of repeats* `30`.
- **Run every night at 03:00 for one hour:** *Start at* `03:00:00`, Repeat every `1 min`, *Run for* `1 hour`.
- **Type a phrase and press Enter every 10 s:** record with *Keyboard* ticked → Repeat every `10 s`.

## Troubleshooting
| Problem | Solution |
|---|---|
| Nothing happens when the app starts | Check `%TEMP%\ProAutoClicker_error.txt`. Right-click the exe → *Properties* → tick **Unblock**. |
| Antivirus deletes or blocks the exe | Tools that simulate input are often flagged as false positives. Add an exclusion, or [build from source](#build-from-source). |
| It doesn't click inside some programs | Run Pro Auto Clicker as administrator (right-click → *Run as administrator*). |
| Clicks land in the wrong place | Patterns use screen coordinates. Keep the same window positions and screen resolution as when you recorded. |
| A hotkey doesn't respond | Another program uses that key. Use the buttons, or pick another emergency stop key. |
| Keys are not replayed in a game | Some games block simulated input. This tool is not designed to work around that. |

## Privacy and safety
- The app makes **no network connections** and collects nothing.
- Settings are stored in `%APPDATA%\ProAutoClicker\settings.txt`.
- **Never record passwords.** Keystrokes are stored as key codes in memory and in the `.acp` files you save.
- Use it responsibly. Respect the terms of the websites, games and services you automate.

## Build from source
You do not need Visual Studio. Windows already contains the C# compiler.

```bat
git clone <this repository>
cd ProAutoClicker
build.bat
```
The result is `dist\ProAutoClicker.exe`.

### Project layout
```
src/            C# source (WinForms, .NET Framework 4, C# 5)
  Recorder.cs   mouse + keyboard low-level hooks
  Player.cs     precise event playback
  MainForm.cs   UI, scheduler, hotkeys, tray
  OverlayForm.cs   live progress overlay
assets/         icon and social preview
docs/           screenshots
build.bat       one-click build
```

## Roadmap
- [x] Mouse recording and scheduling
- [x] Keyboard recording
- [x] Live progress overlay, optional interval, tray icon
- [ ] Edit recorded events (delete / change delays)
- [ ] Android version (separate project)

## Support the project
It's free and open source. If it saves you time, a ⭐ on the repository helps others find it.

## Contributing
Issues and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License
[MIT](LICENSE)
