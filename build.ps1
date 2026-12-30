# Builds dist\UmiguriTools.exe with the C# compiler that ships with Windows.
param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$common = '/nologo', '/optimize+', '/codepage:65001', '/platform:anycpu', '/warnaserror+',
    '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:Microsoft.CSharp.dll'
$src = 'Lang', 'Settings', 'Charts', 'SusConverter', 'Library', 'Actions', 'GameFinder', 'MainForm' | ForEach-Object { "src\$_.cs" }
New-Item -ItemType Directory -Force dist, obj | Out-Null

if ($Test) {
    & $csc $common /target:exe /out:obj\Tests.exe /win32manifest:src\app.manifest /win32icon:assets\app.ico $src tests\Tests.cs
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    & .\obj\Tests.exe
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
& $csc $common /target:winexe /out:dist\UmiguriTools.exe /win32manifest:src\app.manifest /win32icon:assets\app.ico $src src\Program.cs
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Get-Item dist\UmiguriTools.exe
