# Publishes an installer made by package.ps1, so that installed plugins offer it as an update.
# Also publishes the download page in web, and a copy of the installer named YouTubeMCE-Setup.exe,
# so that links to the latest version never change.
# Usage: powershell -ExecutionPolicy Bypass -File publish.ps1 [-Notes "What's new"] [-Installer <file>]
# Takes the newest installer in dist by default. Try that installer before publishing it.
param(
    [string]$Notes = '',
    [string]$Installer,
    [string]$Destination = '\\raduserver.home.radutek.uk\ServerAppData\wwwroot\pub\windows\youtubemce',
    [string]$Url = 'http://pub.radutek.uk/windows/youtubemce/',
    [string]$KeyFile = (Join-Path $env:USERPROFILE '.youtubemce\update-key.xml')
)

$ErrorActionPreference = 'Stop'
if (-not $Installer) {
    $newest = Get-ChildItem (Join-Path $PSScriptRoot 'dist\YouTubeMCE-Setup-*.exe') | Sort-Object LastWriteTime | Select-Object -Last 1
    if (-not $newest) { throw 'No installer in dist - run package.ps1 first.' }
    $Installer = $newest.FullName
}
$file = Get-Item $Installer
if ($file.Name -notmatch '^YouTubeMCE-Setup-(\d+\.\d+\.\d+\.\d+)\.exe$') { throw "Unexpected installer name: $($file.Name)" }
$version = [version]$Matches[1]

$published = Join-Path $Destination 'latest.xml'
if (Test-Path $published) {
    $current = [version]([xml](Get-Content $published -Raw -Encoding UTF8)).update.version
    if ($version -lt $current) { throw "Version $current is already published, and is newer than $version." }
}

# Describe and sign it.
$escape = { param($text) [Security.SecurityElement]::Escape($text) }
$hash = (Get-FileHash $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$xml = @"
<?xml version="1.0" encoding="utf-8"?>
<update>
  <version>$version</version>
  <file>$($file.Name)</file>
  <size>$($file.Length)</size>
  <sha256>$hash</sha256>
  <notes>$(& $escape $Notes)</notes>
</update>
"@
$bytes = (New-Object Text.UTF8Encoding($false)).GetBytes($xml)
if (-not (Test-Path $KeyFile)) { throw "Signing key not found: $KeyFile" }
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider((New-Object Security.Cryptography.CspParameters(24)))
$rsa.PersistKeyInCsp = $false
$rsa.FromXmlString([IO.File]::ReadAllText($KeyFile))
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'src\Code\UpdateKey.cs'))
if (-not $source.Contains($rsa.ToXmlString($false))) { throw "$KeyFile doesn't belong to src\Code\UpdateKey.cs, so plugins would refuse this update." }
$signature = [Convert]::ToBase64String($rsa.SignData($bytes, 'SHA256'))

# The installer first, so that latest.xml never names a file that isn't there.
New-Item -ItemType Directory -Force $Destination | Out-Null
Copy-Item $file.FullName $Destination -Force
[IO.File]::WriteAllText((Join-Path $Destination 'latest-signature.txt'), $signature)
[IO.File]::WriteAllBytes($published, $bytes)

# The download page, and the installer under a fixed name for it to link to.
$latest = 'YouTubeMCE-Setup.exe'
Copy-Item $file.FullName (Join-Path $Destination $latest) -Force
$web = Join-Path $PSScriptRoot 'web'
$page = [IO.File]::ReadAllText((Join-Path $web 'index.html')).Replace('__VERSION__', "$version")
[IO.File]::WriteAllText((Join-Path $Destination 'index.html'), $page)
$screenshots = Join-Path $Destination 'screenshots'
New-Item -ItemType Directory -Force $screenshots | Out-Null
Copy-Item (Join-Path $web 'screenshots\*') $screenshots -Force

# Check what the web server really sends.
$check = Join-Path ([IO.Path]::GetTempPath()) "youtubemce-$([guid]::NewGuid()).tmp"
$client = New-Object Net.WebClient
try {
    if ([Convert]::ToBase64String($client.DownloadData($Url + 'latest.xml')) -ne [Convert]::ToBase64String($bytes)) { throw "$($Url)latest.xml is not the file that was just published." }
    if ($client.DownloadString($Url + 'latest-signature.txt') -ne $signature) { throw "$($Url)latest-signature.txt is not the file that was just published." }
    foreach ($name in $file.Name, $latest) {
        $client.DownloadFile($Url + $name, $check)
        if ((Get-FileHash $check -Algorithm SHA256).Hash -ne $hash) { throw "$Url$name is not the file that was just published." }
    }
    if ([Text.Encoding]::UTF8.GetString($client.DownloadData($Url + 'index.html')) -ne $page) { throw "$($Url)index.html is not the page that was just published." }
} finally {
    $client.Dispose()
    if (Test-Path $check) { Remove-Item $check }
}
Write-Host "Published $version`: $Url$($file.Name)"
