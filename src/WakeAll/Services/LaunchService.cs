using System.Diagnostics;
using System.IO;
using WakeAll.Models;

namespace WakeAll.Services;

public static class LaunchService
{
    public static void LaunchProfile(LaunchProfile profile)
    {
        foreach (var app in profile.Apps)
        {
            LaunchApp(app);
        }
    }

    public static bool TryLaunchById(string profileId, out string? error)
    {
        var config = ConfigStore.Load();
        var profile = config.Profiles.FirstOrDefault(p =>
            string.Equals(p.Id, profileId, StringComparison.OrdinalIgnoreCase));

        if (profile is null)
        {
            error = $"未找到启动组合：{profileId}";
            return false;
        }

        LaunchProfile(profile);
        error = null;
        return true;
    }

    public static bool TryLaunchAppByIndex(string profileId, int appIndex, out string? error)
    {
        var config = ConfigStore.Load();
        var profile = config.Profiles.FirstOrDefault(p =>
            string.Equals(p.Id, profileId, StringComparison.OrdinalIgnoreCase));

        if (profile is null)
        {
            error = $"未找到启动组合：{profileId}";
            return false;
        }

        if (appIndex < 0 || appIndex >= profile.Apps.Count)
        {
            error = $"组合「{profile.Name}」中没有第 {appIndex + 1} 个软件。";
            return false;
        }

        LaunchApp(profile.Apps[appIndex]);
        error = null;
        return true;
    }

    public static void LaunchApp(LaunchApp app)
    {
        if (string.IsNullOrWhiteSpace(app.Path))
        {
            return;
        }

        if (!File.Exists(app.Path))
        {
            return;
        }

        if (!app.AllowRelaunch)
        {
            var executablePath = ResolveExecutablePath(app.Path);
            if (!string.IsNullOrWhiteSpace(executablePath) && IsProcessRunning(executablePath))
            {
                return;
            }
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = app.Path,
            Arguments = app.Arguments ?? string.Empty,
            UseShellExecute = true,
        };

        // ShellExecute leaves the child's working directory at the caller's cwd
        // when this is empty, which breaks apps that resolve data files relative
        // to it (e.g. OBS reports "Failed to find locale/en-US.ini").
        var workingDirectory = ResolveWorkingDirectory(app.Path);
        if (!string.IsNullOrEmpty(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        Process.Start(startInfo);
    }

    private static string? ResolveWorkingDirectory(string path)
    {
        // .lnk carries its own "Start in" directory; let the shell use it.
        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            return string.IsNullOrEmpty(directory) ? null : directory;
        }
        catch
        {
            return null;
        }
    }

    private static string? ResolveExecutablePath(string path)
    {
        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            if (ShellLinkService.TryGetTarget(path, out var targetPath, out _)
                && !string.IsNullOrWhiteSpace(targetPath))
            {
                return targetPath;
            }

            return null;
        }

        return path;
    }

    private static bool IsProcessRunning(string executablePath)
    {
        string targetFullPath;
        try
        {
            targetFullPath = Path.GetFullPath(executablePath);
        }
        catch
        {
            return false;
        }

        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var modulePath = process.MainModule?.FileName;
                if (string.IsNullOrWhiteSpace(modulePath))
                {
                    continue;
                }

                if (string.Equals(Path.GetFullPath(modulePath), targetFullPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch
            {
                // Access denied or process exited — treat as not matching.
            }
            finally
            {
                process.Dispose();
            }
        }

        return false;
    }
}
