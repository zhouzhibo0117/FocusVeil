#!/usr/bin/env python3
"""Compile the Windows executable with a Linux .NET SDK and local Windows framework assemblies."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import zipfile


ROOT = Path(__file__).resolve().parents[1]
REFERENCES = [
    "mscorlib.dll", "System.dll", "System.Core.dll", "System.Drawing.dll",
    "System.Windows.Forms.dll", "System.Runtime.Serialization.dll", "System.Xml.dll",
    "System.Xaml.dll", "WPF/WindowsBase.dll", "WPF/PresentationCore.dll",
    "WPF/PresentationFramework.dll", "WPF/WindowsFormsIntegration.dll",
]


def version_key(path):
    return tuple(int(n) for n in re.findall(r"\d+", Path(path).name))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", default="dotnet", help="Path to a Linux dotnet executable")
    parser.add_argument("--framework", type=Path, default=Path("/mnt/c/Windows/Microsoft.NET/Framework64/v4.0.30319"))
    parser.add_argument("--test", action="store_true", help="Run platform-independent tests and compile the Windows-only tests")
    parser.add_argument("--package", action="store_true")
    parser.add_argument("--output", type=Path, default=Path("dist"), help="Output directory, relative to the repository root")
    args = parser.parse_args()
    dotnet = shutil.which(args.dotnet)
    if not dotnet:
        parser.error("A Linux .NET SDK is required. Set --dotnet to its executable.")
    dotnet_root = Path(dotnet).resolve().parent
    compilers = sorted((dotnet_root / "sdk").glob("*/Roslyn/bincore/csc.dll"), key=lambda p: version_key(p.parents[2]))
    if not compilers:
        parser.error("The selected dotnet installation has no C# compiler. Install the SDK, not only the runtime.")
    compiler = compilers[-1]
    framework = args.framework.resolve()
    references = [framework / name for name in REFERENCES]
    for reference in references:
        if not reference.is_file():
            parser.error("Missing Windows framework assembly: " + str(reference))
    build = ROOT / "build"
    dist = args.output.resolve() if args.output.is_absolute() else (ROOT / args.output).resolve()
    build.mkdir(exist_ok=True)
    dist.mkdir(parents=True, exist_ok=True)
    environment = dict(os.environ, DOTNET_CLI_HOME=str(build / ".dotnet"),
                       DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1")
    sources = sorted((ROOT / "src").rglob("*.cs"))
    tests = sorted((ROOT / "tests").glob("*.cs"))
    if args.package:
        args.test = True

    def compile_cs(output, inputs, refs, extra=()):
        command = [dotnet, str(compiler), "/nologo", "/noconfig", "/nostdlib+", "/langversion:5",
                   "/codepage:65001", "/utf8output", "/warn:4", "/warnaserror+", "/platform:anycpu",
                   "/out:" + str(output)]
        command.extend("/reference:" + str(reference) for reference in refs)
        command.extend(extra)
        command.extend(str(source) for source in inputs)
        subprocess.run(command, check=True, cwd=ROOT, env=environment)

    resource = "/resource:" + str(ROOT / "src/UI/MainView.xaml") + ",FocusVeil.MainView.xaml"
    app = build / "FocusVeil.exe"
    print("Compiling the Windows application...", flush=True)
    compile_cs(app, sources, references, [
        "/target:winexe", "/optimize+", resource,
        "/resource:" + str(ROOT / "assets/FocusVeil.ico") + ",FocusVeil.ico",
        "/win32icon:" + str(ROOT / "assets/FocusVeil.ico"),
        "/win32manifest:" + str(ROOT / "assets/app.manifest"),
    ])
    if args.test:
        print("Compiling Windows tests (execution requires Windows)...", flush=True)
        compile_cs(build / "FocusVeil.Tests.exe", sources + tests, references,
                   ["/target:exe", "/define:DESKTOP_TESTS", "/main:FocusVeil.Tests.Suite", resource])
        shutil.copy2(ROOT / "assets/FocusVeil.exe.config", build / "FocusVeil.Tests.exe.config")
        packs = sorted((dotnet_root / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net*"),
                       key=lambda p: version_key(p.parents[1]))
        if not packs:
            parser.error("The .NET reference pack needed to run portable tests is missing.")
        reference_pack = packs[-1]
        tfm = reference_pack.name
        runtime_directory = dotnet_root / "shared/Microsoft.NETCore.App"
        compatible_runtimes = [p for p in runtime_directory.iterdir() if p.name.startswith(tfm[3:] + ".")]
        if not compatible_runtimes:
            parser.error("No installed runtime matches reference pack " + tfm)
        runtime = sorted(compatible_runtimes, key=version_key)[-1].name
        core_tests = build / "FocusVeil.Core.Tests.dll"
        print("Compiling and running portable core tests...", flush=True)
        compile_cs(core_tests, sorted((ROOT / "src/Core").glob("*.cs")) + tests,
                   sorted(reference_pack.glob("*.dll")), ["/target:exe", "/main:FocusVeil.Tests.Suite", resource])
        core_tests.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
            "tfm": tfm, "framework": {"name": "Microsoft.NETCore.App", "version": runtime}}}), encoding="utf-8")
        subprocess.run([dotnet, str(core_tests)], check=True, cwd=ROOT, env=environment)

    try:
        shutil.copy2(app, dist / app.name)
    except PermissionError:
        parser.error("Could not replace FocusVeil.exe. Quit the running app or choose another --output directory.")
    shutil.copy2(ROOT / "assets/FocusVeil.exe.config", dist / "FocusVeil.exe.config")
    for name in ["README.md", "README.zh-CN.md", "LICENSE", "CHANGELOG.md", "CONTRIBUTING.md"]:
        shutil.copy2(ROOT / name, dist / name)
    if (dist / "docs").exists():
        shutil.rmtree(dist / "docs")
    shutil.copytree(ROOT / "docs", dist / "docs")

    if args.package:
        version = re.search(r'const string Version = "([\d.]+)"', (ROOT / "src/Core/AppVersion.cs").read_text()).group(1)
        archive = dist / ("FocusVeil-" + version + "-portable.zip")
        with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as output:
            for name in ["FocusVeil.exe", "FocusVeil.exe.config", "README.md", "README.zh-CN.md", "LICENSE", "CHANGELOG.md", "CONTRIBUTING.md"]:
                output.write(dist / name, name)
            for path in sorted((dist / "docs").rglob("*")):
                if path.is_file():
                    output.write(path, path.relative_to(dist))
        checksum = hashlib.sha256(archive.read_bytes()).hexdigest()
        archive.with_suffix(archive.suffix + ".sha256").write_text(checksum + "  " + archive.name + "\n", encoding="ascii")
        print("Portable package: " + str(archive), flush=True)
    print("Windows executable: " + str(dist / "FocusVeil.exe"), flush=True)
    print("Windows desktop behavior and WPF runtime tests still require a Windows session.", flush=True)


if __name__ == "__main__":
    try:
        main()
    except subprocess.CalledProcessError as error:
        sys.exit(error.returncode)
