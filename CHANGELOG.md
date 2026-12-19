# Changelog
All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/) and the project uses [Semantic Versioning](https://semver.org/).

## [1.0.0]
First public release.

### Added
- Record mouse movement, clicks (left / right / middle), drags and scrolling.
- Play once, with adjustable playback speed.
- Repeat on a schedule: hundredths of a second, seconds, minutes or hours.
- Align runs to the system clock, run immediately on start, or start at a chosen time.
- Stop after a number of repeats and/or after a time limit.
- Configurable emergency stop key (default Shift+F1).
- Hotkeys: F9 record, F7 play once, F6 start/stop.
- Save / load patterns (`.acp` files).
- Dark, high-DPI aware interface; startup errors are written to `%TEMP%\ProAutoClicker_error.txt`.
