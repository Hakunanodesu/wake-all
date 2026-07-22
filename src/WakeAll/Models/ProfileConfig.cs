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
    public string Path { get; set; } = string.Empty;

    public string Arguments { get; set; } = string.Empty;

    public bool AllowRelaunch { get; set; }
}
