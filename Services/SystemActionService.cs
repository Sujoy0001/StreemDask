using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace StreemDask.Services;

public static class SystemActionService
{
    private const uint KeyEventExtended = 0x0001;
    private const uint KeyEventKeyUp = 0x0002;
    private const byte VolumeMuteKey = 0xAD;
    private const byte VolumeDownKey = 0xAE;
    private const byte VolumeUpKey = 0xAF;

    public static void Execute(string target)
    {
        switch (target.ToLowerInvariant())
        {
            case "action:camera":
                Process.Start(new ProcessStartInfo("microsoft.windows.camera:") { UseShellExecute = true });
                break;
            case "action:mute":
                PressMediaKey(VolumeMuteKey);
                break;
            case "action:sound-down":
                PressMediaKey(VolumeDownKey);
                break;
            case "action:sound-up":
                PressMediaKey(VolumeUpKey);
                break;
            case "action:brightness-down":
                AdjustBrightness(-10);
                break;
            case "action:brightness-up":
                AdjustBrightness(10);
                break;
            case "action:lock":
                if (!LockWorkStation()) throw new Win32Exception(Marshal.GetLastWin32Error());
                break;
            case "action:sleep":
                if (!SetSuspendState(false, false, false)) throw new Win32Exception(Marshal.GetLastWin32Error());
                break;
            default:
                throw new InvalidOperationException($"Unknown launcher action: {target}");
        }
    }

    private static void PressMediaKey(byte key)
    {
        keybd_event(key, 0, KeyEventExtended, UIntPtr.Zero);
        keybd_event(key, 0, KeyEventExtended | KeyEventKeyUp, UIntPtr.Zero);
    }

    private static void AdjustBrightness(int amount)
    {
        var command = "$m=Get-WmiObject -Namespace root/WMI -Class WmiMonitorBrightness; " +
                      "if ($m) { $v=[int](($m | Measure-Object -Property CurrentBrightness -Average).Average); " +
                      $"$n=[Math]::Max(0,[Math]::Min(100,$v+({amount}))); " +
                      "Get-WmiObject -Namespace root/WMI -Class WmiMonitorBrightnessMethods | " +
                      "ForEach-Object { $_.WmiSetBrightness(1,[byte]$n) } }";
        var startInfo = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-NonInteractive");
        startInfo.ArgumentList.Add("-Command");
        startInfo.ArgumentList.Add(command);
        Process.Start(startInfo);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LockWorkStation();

    [DllImport("powrprof.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);
}
