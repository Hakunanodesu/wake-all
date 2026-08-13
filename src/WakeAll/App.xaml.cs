using System.Windows;
using WakeAll.Services;

namespace WakeAll;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var args = e.Args;
        if (TryHandleLaunchCommand(args))
        {
            Shutdown();
            return;
        }

        var window = new MainWindow();
        window.Show();
    }

    private static bool TryHandleLaunchCommand(string[] args)
    {
        if (args.Length >= 3
            && string.Equals(args[0], "launch-app", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(args[2], out var appIndex))
        {
            LaunchService.TryLaunchAppByIndex(args[1], appIndex, out _);
            return true;
        }

        if (args.Length >= 2
            && string.Equals(args[0], "launch", StringComparison.OrdinalIgnoreCase))
        {
            LaunchService.TryLaunchById(args[1], out _);
            return true;
        }

        return false;
    }
}
