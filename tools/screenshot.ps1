# Dev helper: optionally sends keys to Media Center, then captures the Media Center window.
# Usage: screenshot.ps1 -Out file.png [-Keys "{DOWN}{ENTER}"] [-Delay 2]
param([Parameter(Mandatory)][string]$Out, [string]$Keys, [int]$Delay = 2, [string]$ProcessName = 'ehshell')

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Win {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
}
'@

$p = Get-Process $ProcessName -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
if ($p) { [Win]::SetForegroundWindow($p.MainWindowHandle) | Out-Null; Start-Sleep -Milliseconds 400 }

if ($Keys) {
    foreach ($k in ($Keys -split '\|')) { 
        # Never type into another program, e.g. when someone is using the PC.
        if (-not $p -or [Win]::GetForegroundWindow() -ne $p.MainWindowHandle) { throw "$ProcessName is not in front; keys not sent." }
        [System.Windows.Forms.SendKeys]::SendWait($k); Start-Sleep -Milliseconds 500 }
}
Start-Sleep -Seconds $Delay

if (-not $p) { throw "$ProcessName window not found." }
$r = New-Object Win+RECT
[Win]::GetWindowRect($p.MainWindowHandle, [ref]$r) | Out-Null
$b = New-Object System.Drawing.Rectangle $r.Left, $r.Top, ($r.Right - $r.Left), ($r.Bottom - $r.Top)
$bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
Write-Host "Saved $Out ($($b.Width)x$($b.Height))"

