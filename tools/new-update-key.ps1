# One-time setup: creates the key that signs updates, and src\Code\UpdateKey.cs with its public half.
# Installed plugins only accept updates signed with this key, so back it up, and never commit it.
param([string]$KeyFile = (Join-Path $env:USERPROFILE '.youtubemce\update-key.xml'))

$ErrorActionPreference = 'Stop'
if (Test-Path $KeyFile) { throw "$KeyFile already exists. A new key would cut off everyone who has the plugin." }
New-Item -ItemType Directory -Force (Split-Path $KeyFile) | Out-Null

$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider(3072, (New-Object Security.Cryptography.CspParameters(24)))
$rsa.PersistKeyInCsp = $false
[IO.File]::WriteAllText($KeyFile, $rsa.ToXmlString($true))
$code = @"
namespace YouTubeMCE
{
    /// <summary>The public half of the key that signs updates. Made by tools\new-update-key.ps1.</summary>
    internal static class UpdateKey
    {
        public const string Public = "$($rsa.ToXmlString($false))";
    }
}
"@
[IO.File]::WriteAllText((Join-Path (Split-Path $PSScriptRoot) 'src\Code\UpdateKey.cs'), $code + "`r`n")
Write-Host "Created $KeyFile. Back it up."
