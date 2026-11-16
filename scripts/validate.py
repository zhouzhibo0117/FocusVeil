#!/usr/bin/env python3
"""Check release metadata and embedded UI resources without Windows or dependencies."""
from pathlib import Path
import json
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
XAML = "{http://schemas.microsoft.com/winfx/2006/xaml}"
MSBUILD = {"m": "http://schemas.microsoft.com/developer/msbuild/2003"}


def validate():
    errors = []
    sdk = json.loads((ROOT / "global.json").read_text(encoding="utf-8"))["sdk"]["version"]
    test_project = ET.parse(ROOT / "tests/FocusVeil.Core.Tests.csproj")
    if test_project.getroot().findtext("PropertyGroup/TargetFramework") != "net" + ".".join(sdk.split(".")[:2]):
        errors.append("The core test framework must match the SDK major and minor version.")
    for workflow in sorted((ROOT / ".github/workflows").glob("*.yml")):
        for action in re.findall(r"uses:\s+(\S+)", workflow.read_text(encoding="utf-8")):
            if not action.startswith("./") and not re.fullmatch(r"[\w.-]+/[\w./-]+@[0-9a-f]{40}", action):
                errors.append("Action must be pinned to a commit in " + workflow.name + ": " + action)
    version_source = (ROOT / "src/Core/AppVersion.cs").read_text(encoding="utf-8")
    version = re.search(r'const string Version = "(\d+\.\d+\.\d+)"', version_source).group(1)
    assembly = re.search(r'const string AssemblyVersion = "([\d.]+)"', version_source).group(1)
    manifest = ET.parse(ROOT / "assets/app.manifest")
    identity = manifest.getroot().find("{urn:schemas-microsoft-com:asm.v1}assemblyIdentity")
    if assembly != version + ".0" or identity.get("version") != assembly:
        errors.append("Application and manifest versions disagree.")

    project = ET.parse(ROOT / "FocusVeil.csproj")
    embedded = project.findall(".//m:EmbeddedResource", MSBUILD)
    resources = {item.find("m:LogicalName", MSBUILD).text: item.get("Include") for item in embedded}
    if resources.get("FocusVeil.MainView.xaml") != r"src\UI\MainView.xaml":
        errors.append("The project must embed the current settings view.")
    for source in resources.values():
        if not (ROOT / source.replace("\\", "/")).is_file():
            errors.append("Missing embedded resource: " + source)

    view_source = (ROOT / "src/UI/MainView.xaml").read_text(encoding="utf-8")
    view = ET.fromstring(view_source)
    def check_names(element, names):
        # Every WPF template owns a separate namescope (e.g. PART_Track).
        if element.tag.rsplit("}", 1)[-1] in {"ControlTemplate", "DataTemplate"}:
            names = set()
        name = element.get(XAML + "Name")
        if name in names:
            errors.append("Duplicate element name in a XAML namescope: " + name)
        if name:
            names.add(name)
        for child in element:
            check_names(child, names)

    check_names(view, set())
    keys = {item.get(XAML + "Key") for item in view.iter() if item.get(XAML + "Key")}
    for key in re.findall(r"(?:DynamicResource|StaticResource) (\w+)", view_source):
        if key not in keys:
            errors.append("Missing XAML resource: " + key)
    catalog = (ROOT / "src/Core/TextCatalog.cs").read_text(encoding="utf-8")
    translations = re.findall(r'^\s*\{ "(\w+)", new\[\]', catalog, re.M)
    if len(translations) != len(set(translations)):
        errors.append("Translation keys must be unique.")
    for key in set(re.findall(r"Text\[(\w+)\]", view_source)):
        if key not in translations:
            errors.append("Missing translation: " + key)
    for source in [*sorted(ROOT.glob("README*.md")), ROOT / "CONTRIBUTING.md", ROOT / "CHANGELOG.md", *sorted((ROOT / "docs").glob("*.md"))]:
        for target in re.findall(r"\]\(([^()\s]+)\)", source.read_text(encoding="utf-8")):
            if re.match(r"[a-z]+://|#", target):
                continue
            if not (source.parent / target.split("#", 1)[0]).exists():
                errors.append("Broken documentation link in " + source.name + ": " + target)
    if errors:
        print("\n".join("ERROR " + error for error in errors), file=sys.stderr)
        return 1
    print("Validated version " + version + ", embedded resources, XAML keys, translations and documentation links.")
    return 0


if __name__ == "__main__":
    sys.exit(validate())
