namespace WakeAll.Services;

public static class ShellLinkService
{
    public static bool TryGetTarget(string linkPath, out string targetPath, out string arguments)
    {
        targetPath = string.Empty;
        arguments = string.Empty;

        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null)
            {
                return false;
            }

            dynamic shell = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException("无法创建 WScript.Shell。");
            dynamic shortcut = shell.CreateShortcut(linkPath);
            targetPath = (string)(shortcut.TargetPath ?? string.Empty);
            arguments = (string)(shortcut.Arguments ?? string.Empty);
            return !string.IsNullOrWhiteSpace(targetPath);
        }
        catch
        {
            return false;
        }
    }
}
