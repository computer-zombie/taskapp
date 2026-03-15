using System;
using System.IO;
using Microsoft.Win32;

namespace TopRightTasks.Services;

public static class StartupService
{
    private const string AppName = "TopRightTasks";
    private const string RunKey  = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(AppName) is not null;
    }

    public static void Enable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
                  ?? Environment.ProcessPath ?? string.Empty;
        key?.SetValue(AppName, $"\"{exe}\"");
    }

    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(AppName, throwOnMissingValue: false);
    }

    public static void SetEnabled(bool enabled)
    {
        if (enabled) Enable(); else Disable();
    }
}
