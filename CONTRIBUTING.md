# Contributing

## Build

The Windows build uses the compiler included with .NET Framework 4.8. No NuGet dependencies are required.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1 -Run
```

Visual Studio users can open `FocusVeil.csproj` with the .NET Framework 4.8 targeting pack installed.

## Test

Run the core, native window and WPF tests on Windows:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test.ps1 -TargetPlatform x86
```

Portable core tests require the .NET 10 SDK. Repository checks require Python 3.9+:

```bash
dotnet run --project tests/FocusVeil.Core.Tests.csproj --configuration Release
python3 scripts/validate.py
python3 tests/test_verify_package.py
```

Changes to rendering, displays or UI also need [desktop acceptance testing](docs/ACCEPTANCE.md). Record the Windows version, display layout, scaling and results in the PR.

## Package

The package command runs the Windows tests before creating a portable ZIP and SHA-256 checksum in `dist/`. ZIP entry paths use `/` on every platform:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1 -Package
```

If the app is running from `dist/`, use `-Destination build/release` to build into another directory.

Verify the resulting archive before distribution:

```bash
python3 scripts/verify-package.py dist/FocusVeil-1.4.1-portable.zip
```

CI also verifies the Windows-generated package on Linux to catch path and archive portability issues.

Linux / WSL cross-compilation requires a Linux .NET SDK and access to Windows Framework assemblies:

```bash
python3 scripts/build-cross.py --dotnet /path/to/dotnet --package
```

Use `--framework` to specify the Framework directory. The default is `/mnt/c/Windows/Microsoft.NET/Framework64/v4.0.30319`. This runs the core tests and compiles the Windows tests; execute the latter on Windows.

Use `--output build/release` to leave a running copy in `dist/` untouched.

## Code

See [Architecture](docs/ARCHITECTURE.md) for the thread model and source layout.

- Keep C# 5 / .NET Framework 4.8 compatibility.
- Add UI strings to both languages in `TextCatalog`; use `ThemePalette` for colors.
- Keep native callbacks limited to recording events. Use physical pixels for window geometry.
- Add regression tests for behavior fixes. Follow `.editorconfig`.
- Keep generated files, local settings and logs out of commits.

PRs should describe the problem, resulting behavior and validation. Update `CHANGELOG.md` for releases and keep the application version consistent with the manifest. Change the settings schema only when required by the data format.
