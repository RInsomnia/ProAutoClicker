# Contributing

Thanks for helping! The project is intentionally small: one portable `.exe`, no installer, no dependencies.

## Ground rules
- Keep it lightweight: only the .NET Framework that ships with Windows 10/11 (no NuGet packages).
- C# 5 syntax (the compiler built into Windows). No `$""` strings, no `?.`, no expression-bodied members.
- Build with `build.bat`; it must compile with no warnings you introduced.

## Workflow
1. Fork the repo and create a branch: `git checkout -b feature/my-idea`.
2. Make your change and test it on Windows 10 or 11.
3. Update `CHANGELOG.md`.
4. Open a pull request and describe what you changed and why.

## Reporting bugs
Use the *Bug report* issue template and include your Windows version and screen scaling.
