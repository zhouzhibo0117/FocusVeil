[CmdletBinding()]
param([switch]$Run, [switch]$Package, [string]$Destination = 'dist')
. (Join-Path $PSScriptRoot 'common.ps1')
$stagingPath = Join-Path $stagingDirectory 'FocusVeil.exe'
$compilerArguments = $baseArguments + @('/target:winexe', '/platform:anycpu', '/optimize+', ('/out:' + $stagingPath),
    ('/win32manifest:' + (Join-Path $projectRoot 'assets\app.manifest')),
    ('/win32icon:' + (Join-Path $projectRoot 'assets\FocusVeil.ico')),
    ('/resource:' + (Join-Path $projectRoot 'assets\FocusVeil.ico') + ',FocusVeil.ico')) + $sourceFiles
Write-Host 'Compiling FocusVeil...'
& $compilerPath @compilerArguments
if ($LASTEXITCODE -ne 0) { throw "Compilation failed (exit code $LASTEXITCODE)." }
# A release package is created only after the Windows tests pass.
if ($Package) { & (Join-Path $PSScriptRoot 'test.ps1') }
$outputDirectory = if ([IO.Path]::IsPathRooted($Destination)) { $Destination } else { Join-Path $projectRoot $Destination }
[void](New-Item -ItemType Directory -Path $outputDirectory -Force)
$outputPath = Join-Path $outputDirectory 'FocusVeil.exe'
try { Copy-Item $stagingPath $outputPath -Force }
catch { throw 'Could not replace FocusVeil.exe. Quit the running app or choose another -Destination directory.' }
Copy-Item (Join-Path $projectRoot 'assets\FocusVeil.exe.config') (Join-Path $outputDirectory 'FocusVeil.exe.config') -Force
foreach ($name in @('README.md', 'README.zh-CN.md', 'LICENSE', 'CHANGELOG.md', 'CONTRIBUTING.md')) {
    Copy-Item (Join-Path $projectRoot $name) $outputDirectory -Force
}
$docsDirectory = Join-Path $outputDirectory 'docs'
if (Test-Path $docsDirectory) { Remove-Item $docsDirectory -Recurse -Force }
Copy-Item (Join-Path $projectRoot 'docs') $outputDirectory -Recurse
Write-Host "Windows executable: $outputPath"
if ($Package) {
    $versionSource = Get-Content (Join-Path $projectRoot 'src\Core\AppVersion.cs') -Raw -Encoding UTF8
    if ($versionSource -notmatch 'const string Version = "([\d.]+)"') { throw 'The application version is missing.' }
    $archivePath = Join-Path $outputDirectory ('FocusVeil-' + $Matches[1] + '-portable.zip')
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (Test-Path $archivePath) { Remove-Item $archivePath -Force }
    $zip = [System.IO.Compression.ZipFile]::Open($archivePath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in @('FocusVeil.exe', 'FocusVeil.exe.config', 'README.md', 'README.zh-CN.md', 'LICENSE', 'CHANGELOG.md', 'CONTRIBUTING.md')) {
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, (Join-Path $outputDirectory $name), $name, [System.IO.Compression.CompressionLevel]::Optimal)
        }
        foreach ($file in Get-ChildItem $docsDirectory -Recurse -File | Sort-Object FullName) {
            $relative = $file.FullName.Substring($docsDirectory.Length).TrimStart('\', '/').Replace('\', '/')
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, $file.FullName, ('docs/' + $relative), [System.IO.Compression.CompressionLevel]::Optimal)
        }
    }
    finally { $zip.Dispose() }
    $hash = (Get-FileHash $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $checksum = $hash + '  ' + (Split-Path $archivePath -Leaf)
    [IO.File]::WriteAllText(($archivePath + '.sha256'), $checksum + "`n", [Text.Encoding]::ASCII)
    Write-Host "Portable package: $archivePath"
}
if ($Run) { Start-Process -FilePath $outputPath }
