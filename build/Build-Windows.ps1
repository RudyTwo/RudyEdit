# Windows 11 build. Requires .NET 10 SDK; Inno Setup 6 for the EXE installer.
param([switch]$SkipTests)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'src\RudyVim.Desktop\RudyVim.Desktop.csproj'
$tests = Join-Path $root 'tests\RudyVim.Core.Tests\RudyVim.Core.Tests.csproj'
$output = Join-Path $root 'dist\windows-x64'
New-Item -ItemType Directory -Force $output | Out-Null

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'The .NET 10 SDK is required.' }
if (-not $SkipTests) {
    & dotnet run --project $tests --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'Core regression tests failed.' }
}
& dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false -p:IncludeNativeLibrariesForSelfExtract=true -o $output
if ($LASTEXITCODE -ne 0) { throw 'Windows publish failed.' }
if (-not (Test-Path (Join-Path $output 'RudyVim.exe'))) { throw 'RudyVim.exe was not produced.' }

$iss = Join-Path $root 'packaging\windows\RudyVim.iss'
$iscc = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
if (-not $iscc) {
    $fallback = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6\ISCC.exe'
    if (Test-Path $fallback) { $iscc = $fallback }
}
if ($iscc) {
    & $iscc $iss
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed.' }
    Write-Host "Setup EXE created in $root\dist\installers"
} else {
    Write-Warning "Inno Setup not installed. Published Windows app: $output\RudyVim.exe"
}
