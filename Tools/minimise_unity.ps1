# one-shot (no watcher): hide every Unity Editor window completely (no taskbar button, cannot take focus or switch virtual desktop).
# Handles are remembered in Tools/unity_hidden.txt; run with -Show to bring the Editor back (minimised, not activated).
param([switch]$Show)
Add-Type @"
using System; using System.Runtime.InteropServices; using System.Collections.Generic;
public static class UW {
  public delegate bool EP(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EP f, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
  public static List<IntPtr> Visible(uint pid) { var l = new List<IntPtr>(); EnumWindows((h, p) => { uint q; GetWindowThreadProcessId(h, out q); if (q == pid && IsWindowVisible(h) && GetWindow(h, 4) == IntPtr.Zero) l.Add(h); return true; }, IntPtr.Zero); return l; }
}
"@
$f = Join-Path $PSScriptRoot 'unity_hidden.txt'
if ($Show) { if (Test-Path $f) { Get-Content $f | ForEach-Object { [UW]::ShowWindow([IntPtr][int64]$_, 4) | Out-Null }; Remove-Item $f }; return }
$fg = [UW]::GetForegroundWindow(); $fgPid = 0; [UW]::GetWindowThreadProcessId($fg, [ref]$fgPid) | Out-Null
$stole = $false
Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object {
  if ($_.Id -eq $fgPid) { $stole = $true }
  foreach ($h in [UW]::Visible([uint32]$_.Id)) { [UW]::ShowWindow($h, 0) | Out-Null; Add-Content $f ([int64]$h) }
}
# never call SetForegroundWindow here: activating a window on another virtual desktop switches the user's desktop
