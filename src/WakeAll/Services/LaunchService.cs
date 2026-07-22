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

        var startInfo = new ProcessStartInfo
        {
            FileName = app.Path,
            Arguments = app.Arguments ?? string.Empty,
            UseShellExecute = true,
        };

        Process.Start(startInfo);
    }
}
