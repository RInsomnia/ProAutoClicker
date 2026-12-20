# Security Policy

## Supported versions
Only the latest release receives fixes.

## Reporting a vulnerability
Please **do not** open a public issue for security problems.

Use GitHub's private reporting instead: open the **Security** tab of this repository and click **Report a vulnerability**. Include the steps to reproduce and your Windows version. You will get a reply as soon as possible.

## About antivirus warnings
Pro Auto Clicker simulates mouse and keyboard input, so some antivirus engines may flag it by mistake (a "false positive"). The full source is in `src/`, the program makes no network connections, and every release lists the SHA-256 of the exe so you can verify your download. If you think a detection is wrong, you can build the exe yourself with `build.bat`.
