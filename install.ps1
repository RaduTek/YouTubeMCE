# Installs (or with -Uninstall removes) the YouTube plugin. Asks for administrator rights.
# Works from the repository after a build, or from a copy of the bin folder on another PC.
# Has to run on Windows 7's PowerShell 2.0, and without the .NET SDK.
# Usage: powershell -ExecutionPolicy Bypass -File install.ps1 [-Uninstall]
param([switch]$Uninstall)

$ErrorActionPreference = 'Stop'
$script = $MyInvocation.MyCommand.Path
$source = Split-Path $script
if (-not (Test-Path (Join-Path $source 'YouTubeMCE.dll'))) { $source = Join-Path $source 'bin' }
$log = Join-Path $source 'install.log'

$admin = [Security.Principal.WindowsBuiltInRole]::Administrator
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole($admin)
if (-not $isAdmin) {
    $argList = "-NoProfile -ExecutionPolicy Bypass -File `"$script`""
    if ($Uninstall) { $argList += ' -Uninstall' }
    $p = Start-Process powershell -Verb RunAs -ArgumentList $argList -Wait -PassThru
    if (Test-Path $log) { Get-Content $log }
    exit $p.ExitCode
}

function Write-Log([string]$text) {
    Write-Host $text
    if (Test-Path $source) { Add-Content $log $text }
}

# The folder of one version in the global assembly cache for .NET 2.0 to 3.5.
function Get-GacFolder([string]$dll) {
    $name  = [Reflection.AssemblyName]::GetAssemblyName($dll)
    $token = -join ($name.GetPublicKeyToken() | ForEach-Object { $_.ToString('x2') })
    Join-Path $env:windir "assembly\GAC_MSIL\YouTubeMCE\$($name.Version)__$token"
}

if (Test-Path $log) { Remove-Item $log }
$code = 0
try {
    # A 32-bit PowerShell on 64-bit Windows would use the wrong Program Files and miss ehome's tools.
    if ($env:PROCESSOR_ARCHITEW6432) { throw 'Run this from the normal (64-bit) PowerShell.' }
    $register = Join-Path $env:windir 'ehome\RegisterMCEApp.exe'
    if (-not (Test-Path $register)) { throw 'Windows Media Center is not installed on this PC.' }

    $installDir = Join-Path $env:ProgramFiles 'YouTubeMCE'
    $dll = Join-Path $installDir 'YouTubeMCE.dll'
    $xml = Join-Path $installDir 'Registration.xml'
    [Reflection.Assembly]::LoadWithPartialName('System.EnterpriseServices') | Out-Null
    $gac = New-Object System.EnterpriseServices.Internal.Publish

    if (-not $Uninstall) {
        foreach ($file in 'YouTubeMCE.dll', 'Registration.xml') {
            if (-not (Test-Path (Join-Path $source $file))) { throw "$file not found in $source - run build.ps1 first." }
        }
        # The images are the ones the registration mentions.
        $text = [IO.File]::ReadAllText((Join-Path $source 'Registration.xml'))
        $images = @([regex]::Matches($text, '__INSTALLDIR__\\([^"]+)') | ForEach-Object { $_.Groups[1].Value })
        foreach ($file in $images) {
            if (-not (Test-Path (Join-Path $source $file))) { throw "$file not found in $source, but Registration.xml uses it." }
        }
    }
    if (Get-Process ehshell -ErrorAction SilentlyContinue) {
        Write-Log 'Media Center is running. Close and reopen it afterwards so it loads the new version.'
    }

    # Always remove the previous install first.
    if (Test-Path $xml) { & $register /allusers $xml /u | Out-Null }
    if (Test-Path $dll) { $gac.GacRemove($dll) }
    if (Test-Path $installDir) { Remove-Item -Recurse -Force $installDir }
    # Media Center's own copy of the Extras icon. It compares local time with UTC, so east of
    # Greenwich it can keep showing an old icon after a reinstall.
    $icon = Join-Path $env:APPDATA 'Microsoft\eHome\mcl_images\8b66ec09-f290-422c-855a-5f02bb42d73f.png'
    if (Test-Path $icon) { Remove-Item -Force $icon }

    if ($Uninstall) {
        Write-Log 'Uninstalled.'
    } else {
        New-Item -ItemType Directory -Force $installDir | Out-Null
        foreach ($file in @('YouTubeMCE.dll') + $images) { Copy-Item (Join-Path $source $file) $installDir }
        [IO.File]::WriteAllText($xml, $text.Replace('__INSTALLDIR__', $installDir))

        # GacInstall doesn't report errors, so look for the result.
        $gac.GacInstall($dll)
        if (-not (Test-Path (Get-GacFolder $dll))) { throw 'The DLL could not be added to the global assembly cache.' }

        & $register /allusers $xml | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "RegisterMCEApp failed ($LASTEXITCODE)" }
        Write-Log 'Installed. Open Media Center: YouTube is on the start menu, and in Extras (or Extras Library).'
    }
} catch {
    Write-Log "ERROR: $_"
    $code = 1
}
exit $code
