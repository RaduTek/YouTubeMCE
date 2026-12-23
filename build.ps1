# Builds bin\YouTubeMCE.dll (markup embedded as resources) and bin\Registration.xml.
# YouTubeMCE.sln does the same in Visual Studio.
# Usage: powershell -ExecutionPolicy Bypass -File build.ps1 [-NoVerify] [-DebugBuild]
# -DebugBuild makes a DLL that can load markup from src\Markup (see "Development" in README.md).
param([switch]$NoVerify, [switch]$DebugBuild)

$ErrorActionPreference = 'Stop'
$root   = $PSScriptRoot
$src    = Join-Path $root 'src'
$obj    = Join-Path $root 'obj'
$bin    = Join-Path $root 'bin'
$mce    = Join-Path $root 'lib\MediaCenter61'   # DLLs from Windows 7, see README.md
$net20  = Join-Path $env:windir 'Microsoft.NET\Framework\v2.0.50727'
$net35  = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\v3.5"
$csc    = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'

if (-not (Test-Path (Join-Path $mce 'Microsoft.MediaCenter.UI.dll'))) {
    throw "Copy Microsoft.MediaCenter.dll and Microsoft.MediaCenter.UI.dll from C:\Windows\ehome on a Windows 7 PC to $mce."
}
New-Item -ItemType Directory -Force $obj, $bin | Out-Null

# 1. Pack the markup.
$resFile = Join-Path $obj 'YouTubeMCE.Resources.resources'
& (Join-Path $root 'tools\pack-markup.ps1') -Out $resFile

# 2. Compile for .NET 3.5 and Media Center 6.1 (Windows 7). Media Center 6.3 redirects
#    6.1 references to itself, so the same DLL runs there too.
$sources = (Get-ChildItem (Join-Path $src 'Code\*.cs')).FullName
$out = Join-Path $bin 'YouTubeMCE.dll'
$define = if ($DebugBuild) { '/define:DEBUG;TRACE' } else { '/define:TRACE' }
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ /debug:pdbonly $define `
    "/out:$out" `
    "/keyfile:$(Join-Path $src 'YouTubeMCE.snk')" `
    "/reference:$(Join-Path $mce 'Microsoft.MediaCenter.dll')" `
    "/reference:$(Join-Path $mce 'Microsoft.MediaCenter.UI.dll')" `
    "/reference:$net20\mscorlib.dll" "/reference:$net20\System.dll" "/reference:$net20\System.Xml.dll" `
    "/reference:$net35\System.Core.dll" "/reference:$net35\System.Xml.Linq.dll" `
    "/resource:$resFile" `
    $sources
if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }
Write-Host "Built $out"

# 3. Write the registration XML and check the markup.
& (Join-Path $root 'tools\finish-build.ps1') -NoVerify:$NoVerify
