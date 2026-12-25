# Sets resolution and display scale of a disposable CI runner. Never run on an operator workstation.
param([int]$Width, [int]$Height, [int]$Scale)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'This script only runs on GitHub Actions.' }
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class CiDisplay {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsW(string device, int mode, byte[] devmode);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsW(byte[] devmode, int flags);
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint paths, byte[] path, ref uint modes, byte[] mode, IntPtr topology);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(byte[] packet);
    [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(byte[] packet);
    static byte[] NewMode() { var m = new byte[220]; BitConverter.GetBytes((short)220).CopyTo(m, 68); return m; }
    public static string Modes() {
        var text = ""; for (int i = 0; ; i++) { var m = NewMode(); if (!EnumDisplaySettingsW(null, i, m)) return text;
            var one = BitConverter.ToInt32(m, 172) + "x" + BitConverter.ToInt32(m, 176) + " "; if (!text.Contains(one)) text += one; }
    }
    public static int Resize(int width, int height) {
        var m = NewMode(); if (!EnumDisplaySettingsW(null, -1, m)) return -100;
        BitConverter.GetBytes(0x180000).CopyTo(m, 72); BitConverter.GetBytes(width).CopyTo(m, 172); BitConverter.GetBytes(height).CopyTo(m, 176);
        return ChangeDisplaySettingsW(m, 0);
    }
    static byte[] Packet(int type, int size) {
        uint paths, modes; int error = GetDisplayConfigBufferSizes(2, out paths, out modes); if (error != 0) throw new Exception("sizes " + error);
        var path = new byte[72 * paths]; var mode = new byte[64 * modes];
        error = QueryDisplayConfig(2, ref paths, path, ref modes, mode, IntPtr.Zero); if (error != 0) throw new Exception("query " + error);
        var p = new byte[size]; BitConverter.GetBytes(type).CopyTo(p, 0); BitConverter.GetBytes(size).CopyTo(p, 4); Array.Copy(path, 0, p, 8, 12); return p;
    }
    public static string Rescale(int scale) {
        int[] values = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };
        var get = Packet(-3, 32); int error = DisplayConfigGetDeviceInfo(get); if (error != 0) return "get " + error;
        int min = BitConverter.ToInt32(get, 20), current = BitConverter.ToInt32(get, 24), max = BitConverter.ToInt32(get, 28);
        int target = Array.IndexOf(values, scale) + min;
        if (target > max) return "max scale is " + values[max - min];
        var set = Packet(-4, 24); BitConverter.GetBytes(target).CopyTo(set, 20); error = DisplayConfigSetDeviceInfo(set);
        return error == 0 ? "" : "set " + error;
    }
}
'@
Write-Host "Modes: $([CiDisplay]::Modes())"
$code = [CiDisplay]::Resize($Width, $Height)
if ($code -ne 0) { throw "Resolution ${Width}x$Height refused: $code" }
Start-Sleep -Seconds 1
$problem = [CiDisplay]::Rescale($Scale)
if ($problem) { throw "Scale $Scale% refused: $problem" }
Start-Sleep -Seconds 2
Write-Host "Display ${Width}x$Height at $Scale%"
