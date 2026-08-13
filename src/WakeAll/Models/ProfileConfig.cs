namespace WakeAll.Models;

public sealed class AppConfig
{
    public List<LaunchProfile> Profiles { get; set; } = [];
}

public sealed class LaunchProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "新组合";

    public List<LaunchApp> Apps { get; set; } = [];
}

public sealed class LaunchApp
{
    public string Name { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string Arguments { get; set; } = string.Empty;

    public bool AllowRelaunch { get; set; }

    public string ResolveDisplayName() => ResolveDisplayName(Name, Path);

    public static string ResolveDisplayName(string? name, string? path)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name.Trim();
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return "(空路径)";
        }

        var fileName = System.IO.Path.GetFileNameWithoutExtension(path);
        return string.IsNullOrWhiteSpace(fileName)
            ? System.IO.Path.GetFileName(path)
            : fileName;
    }
}
