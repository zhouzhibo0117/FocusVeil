# Shared Windows compiler configuration. No NuGet or SDK is required.
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path (Join-Path $frameworkRoot 'csc.exe'))) {
    $frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compilerPath = Join-Path $frameworkRoot 'csc.exe'
if (-not (Test-Path $compilerPath)) { throw 'The .NET Framework compiler is missing. Install .NET Framework 4.8.' }
$runtimeRelease = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -Name Release -ErrorAction SilentlyContinue).Release
if (-not $runtimeRelease -or $runtimeRelease -lt 528040) { throw 'FocusVeil requires .NET Framework 4.8 or later.' }
$stagingDirectory = Join-Path $projectRoot 'build'
[void](New-Item -ItemType Directory -Path $stagingDirectory -Force)
$baseArguments = @('/nologo', '/langversion:5', '/codepage:65001', '/utf8output', '/warn:4', '/warnaserror+')
foreach ($reference in @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll',
    'System.Runtime.Serialization.dll', 'System.Xml.dll', 'System.Xaml.dll', 'WPF\WindowsBase.dll',
    'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll', 'WPF\WindowsFormsIntegration.dll')) {
    $referencePath = Join-Path $frameworkRoot $reference
    if (-not (Test-Path $referencePath)) { throw "Required framework assembly not found: $referencePath" }
    $baseArguments += '/reference:' + $referencePath
}
$baseArguments += '/resource:' + (Join-Path $projectRoot 'src\UI\MainView.xaml') + ',FocusVeil.MainView.xaml'
$sourceFiles = @(Get-ChildItem (Join-Path $projectRoot 'src') -Recurse -Filter '*.cs' | Sort-Object FullName | ForEach-Object { $_.FullName })
