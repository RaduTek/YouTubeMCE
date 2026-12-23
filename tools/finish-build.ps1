# Build step, after compiling: completes the bin folder and checks the markup.
# Used by build.ps1 and YouTubeMCE.csproj. Usage: finish-build.ps1 [-NoVerify]
param([switch]$NoVerify)

$ErrorActionPreference = 'Stop'
$root   = Split-Path $PSScriptRoot
$src    = Join-Path $root 'src'
$obj    = Join-Path $root 'obj'
$bin    = Join-Path $root 'bin'
$out    = Join-Path $bin 'YouTubeMCE.dll'
$ehome  = Join-Path $env:windir 'ehome'
# SDK verifier copy with a .config that redirects it to the 6.3 / CLR4 Media Center assemblies.
$verifier = Join-Path $PSScriptRoot 'mcmlverifier.exe'

# 1. Stamp the public key token and assembly version into the registration XML, and put
#    everything an install needs in bin. install.ps1 fills in the folder.
$name = [System.Reflection.AssemblyName]::GetAssemblyName($out)
$version = $name.Version.ToString()
$token = -join ($name.GetPublicKeyToken() | ForEach-Object { $_.ToString('x2') })
(Get-Content (Join-Path $src 'Registration.xml') -Raw).
    Replace('__TOKEN__', $token).
    Replace('__VERSION__', $version) |
    Set-Content (Join-Path $bin 'Registration.xml') -Encoding UTF8
Copy-Item (Join-Path $src '*.png'), (Join-Path $root 'install.ps1') $bin -Force
Write-Host "Version $version, public key token $token"

# 2. Optionally validate the markup with the SDK's MCML verifier.
if (-not $NoVerify -and (Test-Path $verifier)) {
    # Must run from ehome so the native EhUI.dll can be found.
    # Files that use Media Center's built-in shell controls or handlers are skipped: the
    # verifier cannot load Microsoft.MediaCenter.Shell. That includes pages with an EditBox.
    $verifyDir = Join-Path $obj 'verify'
    if (Test-Path $verifyDir) { Remove-Item -Recurse -Force $verifyDir }
    New-Item -ItemType Directory $verifyDir | Out-Null
    Get-ChildItem (Join-Path $src 'Markup\*.mcml') | ForEach-Object {
        if (Select-String -Path $_.FullName -Pattern '://Microsoft.MediaCenter.Shell[!/]|Resources/EditBox' -Quiet) {
            Write-Host "  verifier skips $($_.Name) (uses shell controls)"
        } else { Copy-Item $_.FullName $verifyDir }
    }
    Push-Location $ehome
    try {
        # Point messages at the real files, so that Visual Studio's error list can open them.
        & $verifier "-assemblyredirect:$bin" "-directory:$verifyDir" |
            ForEach-Object { $_.Replace($verifyDir, (Join-Path $src 'Markup')) }
        if ($LASTEXITCODE -ne 0) { throw "McmlVerifier reported errors ($LASTEXITCODE)" }
    } finally { Pop-Location }
}
