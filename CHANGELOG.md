# Changelog
All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/) and the project uses [Semantic Versioning](https://semver.org/).

## [1.1.0]

### Added
- **Keyboard recording and playback**, together with the mouse. Choose *Mouse*, *Keyboard* or both under *Capture*.
- **Live progress overlay**: a click-through counter in a screen corner (for example `7 / 40`) with countdown and progress bar.
- **"Repeat every" can be switched off**: the next cycle starts right after the previous one, so a repeat count of 30 simply runs 30 cycles back-to-back. The *Stop condition* card has its own **Enabled** switch too.
- **Pattern preview** (timeline) showing clicks and key presses.
- Quick interval presets (1 s, 5 s, 30 s, 1 min, 5 min, 1 h).
- Tray icon with *Show window*, *Start / Stop schedule*, *Emergency stop* and *Exit*.
- Settings are remembered between runs (`%APPDATA%\ProAutoClicker\settings.txt`).
- Tooltips, a *Help* button, a sound and tray notification when a run finishes.
- Window scrolls on small screens instead of being cut off.

### Changed
- Completely redesigned interface.
- Source split into several files under `src/`; `build.bat` now builds all of them.
- Pattern files are now version `ACP2` (older `ACP1` files can still be loaded).

### Fixed
- Hotkey registration failures no longer crash the app.

## [1.0.0]
First public release (mouse recording, scheduling, stop conditions, emergency stop key).
