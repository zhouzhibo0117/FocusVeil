[CmdletBinding()]
param([ValidateSet('anycpu', 'x86', 'x64')][string]$TargetPlatform = 'anycpu')
. (Join-Path $PSScriptRoot 'common.ps1')
$testPath = Join-Path $stagingDirectory ('FocusVeil.Tests.' + $TargetPlatform + '.exe')
$testFiles = @(Get-ChildItem (Join-Path $projectRoot 'tests') -Filter '*.cs' | Sort-Object FullName | ForEach-Object { $_.FullName })
$compilerArguments = $baseArguments + @('/target:exe', ('/platform:' + $TargetPlatform), '/define:DESKTOP_TESTS', '/main:FocusVeil.Tests.Suite', ('/out:' + $testPath)) + $sourceFiles + $testFiles
& $compilerPath @compilerArguments
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
Copy-Item (Join-Path $projectRoot 'assets\FocusVeil.exe.config') ($testPath + '.config') -Force
& $testPath
if ($LASTEXITCODE -ne 0) { throw 'One or more tests failed.' }
