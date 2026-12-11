param([int]$DelaySeconds=5,[string]$Name='main')
$ErrorActionPreference='Stop'
if($Name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid capture name'}
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CaptureWindow {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
'@
[CaptureWindow]::SetProcessDPIAware() | Out-Null
Write-Host "Focus the actual SF Autoclicker window within $DelaySeconds seconds. Ensure it is fully visible."
Start-Sleep -Seconds $DelaySeconds
$hwnd=[CaptureWindow]::GetForegroundWindow(); [uint32]$owner=0
[CaptureWindow]::GetWindowThreadProcessId($hwnd,[ref]$owner) | Out-Null
if((Get-Process -Id $owner).ProcessName -ne 'sf-autoclicker'){throw 'Foreground window is not SF Autoclicker; nothing captured'}
$r=New-Object CaptureWindow+Rect
if(![CaptureWindow]::GetWindowRect($hwnd,[ref]$r)){throw 'Cannot determine window bounds'}
$w=$r.Right-$r.Left; $h=$r.Bottom-$r.Top
if($w -le 0 -or $h -le 0){throw 'Invalid capture area'}
$dir=Join-Path (Split-Path $PSScriptRoot -Parent) 'docs\media'; New-Item -ItemType Directory -Force $dir | Out-Null
$bitmap=New-Object Drawing.Bitmap($w,$h); $graphics=[Drawing.Graphics]::FromImage($bitmap)
try{$graphics.CopyFromScreen($r.Left,$r.Top,0,0,$bitmap.Size);$bitmap.Save((Join-Path $dir "$Name.png"),[Drawing.Imaging.ImageFormat]::Png)}finally{$graphics.Dispose();$bitmap.Dispose()}
Write-Host "Saved genuine Windows capture: $dir\$Name.png"
