# Dev helper: shows a page from src\Preview in McmlPad, with live markup from src\Markup.
# Needs a debug build (build.ps1 -DebugBuild). Prints the process id.
# Usage: preview.ps1 [-Page Preview] [-Size "1366,768"]
param([string]$Page = 'Preview', [string]$Size = '1366,768')

$root = Split-Path $PSScriptRoot
$uri  = 'file://' + $root
$env:PATH = "$env:windir\ehome;$env:PATH"   # so that res://ehres! images load
$p = Start-Process (Join-Path $PSScriptRoot 'McmlPad.exe') -WorkingDirectory "$env:windir\ehome" -PassThru -ArgumentList `
    "-load:$uri\src\Preview\$Page.mcml", "-assemblyredirect:$root\bin", "-size:$Size", `
    "-markupredirect:resx://YouTubeMCE/YouTubeMCE.Resources/,$uri\src\Markup\,.mcml"
$p.Id
