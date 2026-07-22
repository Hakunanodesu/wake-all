using System.IO;

namespace WakeAll.Services;

public sealed class InstalledAppInfo
{
    public required string Name { get; init; }

    public required string Path { get; init; }

    public string Arguments { get; init; } = string.Empty;

    public string IconPath { get; init; } = string.Empty;

    public string SearchText => $"{Name} {Path}";
}

public static class InstalledAppsService
{
    private static readonly object CacheLock = new();
    private static IReadOnlyList<InstalledAppInfo>? _cache;

    public static IReadOnlyList<InstalledAppInfo> GetInstalledApps(bool forceRefresh = false)
    {
        lock (CacheLock)
        {
            if (_cache is not null && !forceRefresh)
            {
                return _cache;
            }

            var byTarget = new Dictionary<string, InstalledAppInfo>(StringComparer.OrdinalIgnoreCase);

            foreach (var root in GetStartMenuRoots())
            {
                if (!Directory.Exists(root))
                {
                    continue;
                }

                IEnumerable<string> links;
                try
                {
                    links = Directory.EnumerateFiles(root, "*.lnk", SearchOption.AllDirectories);
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (IOException)
                {
                    continue;
                }

                foreach (var linkPath in links)
                {
                    TryAdd(byTarget, linkPath);
                }
            }

            _cache = byTarget.Values
                .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            return _cache;
        }
    }

    private static IEnumerable<string> GetStartMenuRoots()
    {
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs");

        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            "Programs");
    }

    private static void TryAdd(Dictionary<string, InstalledAppInfo> byTarget, string linkPath)
    {
        var name = Path.GetFileNameWithoutExtension(linkPath);
        if (string.IsNullOrWhiteSpace(name) || IsUninstallerName(name))
        {
            return;
        }

        if (!TryReadShortcut(linkPath, out var targetPath, out var arguments))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(targetPath)
            || !targetPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || !File.Exists(targetPath))
        {
            return;
        }

        var key = $"{targetPath}\0{arguments}";
        if (byTarget.TryGetValue(key, out var existing))
        {
            if (name.Length < existing.Name.Length)
            {
                byTarget[key] = new InstalledAppInfo
                {
                    Name = name,
                    Path = targetPath,
                    Arguments = arguments,
                    IconPath = linkPath,
                };
            }

            return;
        }

        byTarget[key] = new InstalledAppInfo
        {
            Name = name,
            Path = targetPath,
            Arguments = arguments,
            IconPath = linkPath,
        };
    }

    private static bool IsUninstallerName(string name)
    {
        return name.Contains("卸载", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Uninstall", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Remove ", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryReadShortcut(string linkPath, out string targetPath, out string arguments)
        => ShellLinkService.TryGetTarget(linkPath, out targetPath, out arguments);
}
