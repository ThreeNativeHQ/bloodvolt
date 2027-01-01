# windows.ps1 tap <process> <x> <y>      presses the left button of the mouse at this pixel of the window
# windows.ps1 picture <process> <file>   saves the screen
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public struct P { public int X, Y; }
public static class W {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr w, ref P p);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, UIntPtr e);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
}
'@
[void][W]::SetProcessDPIAware()
if ($args[0] -eq 'picture') {
    $picture = New-Object Drawing.Bitmap([W]::GetSystemMetrics(0), [W]::GetSystemMetrics(1))
    [Drawing.Graphics]::FromImage($picture).CopyFromScreen(0, 0, 0, 0, $picture.Size)
    $picture.Save($args[2])
    exit
}
$window = (Get-Process -Id $args[1]).MainWindowHandle
if ($window -eq 0) { throw 'no window' }
[void][W]::SetForegroundWindow($window)
$at = New-Object P
[void][W]::ClientToScreen($window, [ref]$at)
if (-not [W]::SetCursorPos($at.X + $args[2], $at.Y + $args[3])) { throw 'the mouse did not move' }
Start-Sleep -Milliseconds 200
[W]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 100
[W]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
