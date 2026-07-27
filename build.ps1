# Usage:
# `build.ps1
# -Clean[False, optional]
# -DoNotStart[False, optional]
# -Configuration[Debug, optional]`

param(
    [string]$Configuration = "Debug",
    [switch]$Clean,
    [switch]$DoNotStart
)

if (-not (Test-Path ".\SDUI\SDUI")) {
    Write-Output "SDUI submodule is missing. Initializing and updating submodules..."
    git submodule update --init --recursive
}

taskkill /F /IM RSBot.exe
taskkill /F /IM sro_client.exe

if ($Clean) {
    Write-Output "Performing a clean build..."
    New-Item  -ItemType Directory ".\temp" -ErrorAction SilentlyContinue > $null
    Move-Item ".\Build\User" ".\temp" -ErrorAction SilentlyContinue > $null
    Remove-Item -Recurse -Force ".\Build" -ErrorAction SilentlyContinue > $null
    & dotnet clean RSBot.sln -c $Configuration > $null
}

# RSBot.Loader.Library.vcxproj is a native C++ project (Release|Win32 only) and
# needs VS's MSBuild for the C++ toolset; `dotnet build` can't build it.
# The rest of the solution is SDK-style C# projects, which this machine's VS
# MSBuild install can't build directly (missing .NET SDK resolver -> MSB4236),
# so those go through `dotnet build` instead.
Write-Output "Building native RSBot.Loader.Library (Release|Win32)..."
$vsPath = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property installationPath
$msBuildPath = Join-Path $vsPath "MSBuild\Current\Bin\amd64\MSBuild.exe"
& $msBuildPath ".\Library\RSBot.Loader.Library\RSBot.Loader.Library.vcxproj" /p:Configuration=Release /p:Platform=Win32 /nologo > build.log
if ($LASTEXITCODE -ne 0) {
    Write-Output "Native build FAILED. See build.log."
    exit $LASTEXITCODE
}

Write-Output "Building with '$Configuration' configuration..."
& dotnet build RSBot.Managed.slnf -c $Configuration >> build.log
if ($LASTEXITCODE -ne 0) {
    Write-Output "NOTE: This is a truncated view of the build logs. For the full log, refer to .\build.log"
    Get-Content -Path "build.log" -Tail 100
    exit $LASTEXITCODE
}

if ($Clean) {
    Move-Item ".\temp\User" ".\Build\User" -ErrorAction SilentlyContinue > $null
    Remove-Item -Recurse -Force ".\temp" -ErrorAction SilentlyContinue > $null
}

if (!$DoNotStart) {
    Write-Output "Starting RSBot..."
    & ".\Build\RSBot.exe"
}