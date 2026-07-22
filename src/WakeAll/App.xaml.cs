using System.Windows;
using WakeAll.Services;

namespace WakeAll;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var args = e.Args;
        if (args.Length >= 2
            && string.Equals(args[0], "launch", StringComparison.OrdinalIgnoreCase))
        {
            LaunchService.TryLaunchById(args[1], out _);
            Shutdown();
            return;
        }

        var window = new MainWindow();
        window.Show();
    }
}
