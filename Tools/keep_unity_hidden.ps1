# Keeps the Unity Editor window minimised without taking focus (run in the background while scripted grip runs are going).
Add-Type @"
using System; using System.Runtime.InteropServices;
public class W { [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c); [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h); }
"@
while ($true) {
  Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | ForEach-Object { if (-not [W]::IsIconic($_.MainWindowHandle)) { [W]::ShowWindow($_.MainWindowHandle, 7) | Out-Null } }
  Start-Sleep -Milliseconds 300
}
