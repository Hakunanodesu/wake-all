using System.IO;
using Microsoft.Win32;
using WakeAll.Models;

namespace WakeAll.Services;

public static class ShellMenuService
{
    private const string RootPath = @"Software\Classes\DesktopBackground\Shell\WakeAll";

    public static void Sync(AppConfig config, string executablePath)
    {
        Uninstall();

        using var root = Registry.CurrentUser.CreateSubKey(RootPath)
            ?? throw new InvalidOperationException("无法创建桌面右键菜单注册表项。");

        root.SetValue("MUIVerb", "Wake All");
        root.SetValue("SubCommands", string.Empty);
        root.SetValue("Icon", executablePath);

        using var shell = root.CreateSubKey("shell")
            ?? throw new InvalidOperationException("无法创建菜单子项。");

        WriteCommand(shell, "000_open", "打开 Wake All", $"\"{executablePath}\"", executablePath);

        var index = 1;
        foreach (var profile in config.Profiles)
        {
            var keyName = $"{index:D3}_{SanitizeKey(profile.Id)}";
            WriteProfileMenu(shell, keyName, profile, executablePath);
            index++;
        }
    }

    public static void Uninstall()
    {
        Registry.CurrentUser.DeleteSubKeyTree(RootPath, throwOnMissingSubKey: false);
    }

    public static bool IsInstalled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RootPath);
        return key is not null;
    }

    private static void WriteProfileMenu(
        RegistryKey shell,
        string keyName,
        LaunchProfile profile,
        string executablePath)
    {
        using var item = shell.CreateSubKey(keyName)
            ?? throw new InvalidOperationException($"无法创建菜单项：{keyName}");

        item.SetValue("MUIVerb", string.IsNullOrWhiteSpace(profile.Name) ? "未命名组合" : profile.Name);
        item.SetValue("SubCommands", string.Empty);
        item.SetValue("Icon", executablePath);

        using var nested = item.CreateSubKey("shell")
            ?? throw new InvalidOperationException($"无法创建组合子菜单：{keyName}");

        WriteCommand(
            nested,
            "000_all",
            "启动全部",
            $"\"{executablePath}\" launch {profile.Id}",
            executablePath);

        if (profile.Apps.Count > 0)
        {
            using var allItem = nested.OpenSubKey("000_all", writable: true);
            allItem?.SetValue("SeparatorAfter", string.Empty);
        }

        var appIndex = 0;
        foreach (var app in profile.Apps)
        {
            var appKey = $"{appIndex + 1:D3}_app";
            WriteCommand(
                nested,
                appKey,
                app.ResolveDisplayName(),
                $"\"{executablePath}\" launch-app {profile.Id} {appIndex}",
                ResolveMenuIcon(app, executablePath));
            appIndex++;
        }
    }

    private static void WriteCommand(
        RegistryKey shell,
        string keyName,
        string displayName,
        string commandLine,
        string iconPath)
    {
        using var item = shell.CreateSubKey(keyName)
            ?? throw new InvalidOperationException($"无法创建菜单项：{keyName}");

        item.SetValue("MUIVerb", displayName);
        item.SetValue("Icon", iconPath);

        using var command = item.CreateSubKey("command")
            ?? throw new InvalidOperationException($"无法创建命令项：{keyName}");

        command.SetValue(string.Empty, commandLine);
    }

    private static string ResolveMenuIcon(LaunchApp app, string fallback)
    {
        if (string.IsNullOrWhiteSpace(app.Path) || !File.Exists(app.Path))
        {
            return fallback;
        }

        if (app.Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
            && ShellLinkService.TryGetTarget(app.Path, out var targetPath, out _)
            && File.Exists(targetPath))
        {
            return targetPath;
        }

        return app.Path;
    }

    private static string SanitizeKey(string profileId)
    {
        var chars = profileId
            .Where(c => char.IsLetterOrDigit(c) || c is '-' or '_')
            .ToArray();
        return chars.Length == 0 ? Guid.NewGuid().ToString("N") : new string(chars);
    }
}
