# Builds the widget and runs the tests, using the C# compiler included in Windows (.NET Framework 4.8).
#   .\build.ps1                     build and test
#   .\build.ps1 -Samples <folder>   also save images of the bar, card and menu
param([string]$Samples)

$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

$common = @('/nologo', '/codepage:65001', '/utf8output', '/optimize+', '/warn:4', '/warnaserror+',
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    '/r:System.Web.Extensions.dll')
$common += 'Inter-Regular.ttf', 'Inter-Medium.ttf', 'Inter-SemiBold.ttf', 'OFL.txt' |
    ForEach-Object { "/resource:$(Join-Path $PSScriptRoot "src\fonts\$_"),$_" }
$shared = 'UsageParser.cs', 'UsageReader.cs', 'BarRenderer.cs', 'BarText.cs', 'Native.cs', 'WindowKeeper.cs', 'Theme.cs', 'Style.cs', 'Palette.cs', 'Canvas.cs', 'Typeface.cs',
    'InterFont.cs', 'WindowsFont.cs', 'Glass.cs', 'DockGlass.cs', 'DesktopPicture.cs', 'Metamorf.cs', 'CardRenderer.cs', 'MenuRenderer.cs' |
    ForEach-Object { Join-Path $PSScriptRoot "src\$_" }

$tests = Join-Path $dist 'tests.exe'
& $csc @common /target:exe "/out:$tests" @shared (Join-Path $PSScriptRoot 'tests\Tests.cs')
if ($LASTEXITCODE -ne 0) { throw 'The tests did not compile.' }
if ($Samples) { & $tests $Samples } else { & $tests }
if ($LASTEXITCODE -ne 0) { throw 'Some tests failed.' }
Remove-Item $tests

$exe = Join-Path $dist 'claude-usage-bar.exe'
& $csc @common /target:winexe "/out:$exe" "/win32manifest:$(Join-Path $PSScriptRoot 'src\app.manifest')" "/win32icon:$(Join-Path $PSScriptRoot 'src\app.ico')" (Join-Path $PSScriptRoot 'src\*.cs')
if ($LASTEXITCODE -ne 0) { throw 'The build failed. If the widget is running, quit it first (right-click, Quit).' }
"Done: $exe"
