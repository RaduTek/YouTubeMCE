# Builds the plugin and its installer, dist\YouTubeMCE-Setup-<version>.exe.
# Needs Inno Setup 5.6 (Unicode). Usage: powershell -ExecutionPolicy Bypass -File package.ps1 [-NoVerify]
param([switch]$NoVerify)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$iscc = "${env:ProgramFiles(x86)}\Inno Setup 5\ISCC.exe"
if (-not (Test-Path $iscc)) { throw "Inno Setup 5 not found: $iscc" }

& (Join-Path $root 'build.ps1') -NoVerify:$NoVerify

$name = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $root 'bin\YouTubeMCE.dll'))
$token = -join ($name.GetPublicKeyToken() | ForEach-Object { $_.ToString('x2') })
& $iscc /Q "/DVersion=$($name.Version)" "/DToken=$token" (Join-Path $root 'installer\YouTubeMCE.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC failed ($LASTEXITCODE)" }
Write-Host "Built $(Join-Path $root "dist\YouTubeMCE-Setup-$($name.Version).exe")"
