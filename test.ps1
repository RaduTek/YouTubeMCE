# Builds and runs the console tests. Usage: test.ps1 [-Live]
# -Live also calls the BackTube server from the plugin's settings.
param([switch]$Live)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$obj  = Join-Path $root 'obj'
$csc  = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
# .NET 3.5, like the plugin itself.
$net20 = Join-Path $env:windir 'Microsoft.NET\Framework\v2.0.50727'
$net35 = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\v3.5"
New-Item -ItemType Directory -Force $obj | Out-Null

$code = 'GDataModels', 'GDataParser', 'GDataClient', 'Format', 'HomeFeed', 'AppSettings', 'LocalFeed', 'Updates' |
    ForEach-Object { Join-Path $root "src\Code\$_.cs" }
$exe = Join-Path $obj 'Tests.exe'
& $csc /nologo /noconfig /nostdlib "/out:$exe" `
    "/reference:$net20\mscorlib.dll" "/reference:$net20\System.dll" "/reference:$net20\System.Xml.dll" `
    "/reference:$net35\System.Core.dll" "/reference:$net35\System.Xml.Linq.dll" $code (Join-Path $root 'tests\Tests.cs')
if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }
$testArgs = @((Join-Path $root 'tests\samples'))
if ($Live) { $testArgs += 'live' }
& $exe $testArgs
exit $LASTEXITCODE
