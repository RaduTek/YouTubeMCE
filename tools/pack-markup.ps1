# Build step: packs every src\Markup\*.mcml file into one .resources file.
# resx://YouTubeMCE/YouTubeMCE.Resources/<Name> resolves to the resource <Name>.
# Used by build.ps1 and YouTubeMCE.csproj. Usage: pack-markup.ps1 -Out <file>
param([Parameter(Mandatory)][string]$Out)

$ErrorActionPreference = 'Stop'
$markup = Join-Path (Split-Path $PSScriptRoot) 'src\Markup\*.mcml'
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$writer = New-Object System.Resources.ResourceWriter($Out)
try {
    Get-ChildItem $markup | ForEach-Object {
        $writer.AddResource($_.BaseName, [System.IO.File]::ReadAllBytes($_.FullName))
        Write-Host "  resource: $($_.BaseName)"
    }
} finally { $writer.Close() }
