using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using WakeAll.Models;
using WakeAll.Services;

namespace WakeAll;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<ProfileViewModel> _profiles = [];
    private bool _suppressNameSync;

    public MainWindow()
    {
        InitializeComponent();
        ProfileList.ItemsSource = _profiles;
        LoadConfig();
        SetStatus("已加载配置。修改后请点击「保存并同步右键菜单」。");
    }

    private ProfileViewModel? SelectedProfile => ProfileList.SelectedItem as ProfileViewModel;

    private AppItemViewModel? SelectedApp => AppList.SelectedItem as AppItemViewModel;

    private void LoadConfig()
    {
        _profiles.Clear();
        var config = ConfigStore.Load();
        foreach (var profile in config.Profiles)
        {
            _profiles.Add(ProfileViewModel.FromModel(profile));
        }

        if (_profiles.Count > 0)
        {
            ProfileList.SelectedIndex = 0;
        }
        else
        {
            BindSelectedProfile(null);
        }
    }

    private AppConfig ToConfig()
    {
        return new AppConfig
        {
            Profiles = _profiles.Select(p => p.ToModel()).ToList(),
        };
    }

    private void BindSelectedProfile(ProfileViewModel? profile)
    {
        _suppressNameSync = true;
        try
        {
            if (profile is null)
            {
                ProfileNameBox.Text = string.Empty;
                ProfileNameBox.IsEnabled = false;
                AppList.ItemsSource = null;
                return;
            }

            ProfileNameBox.IsEnabled = true;
            ProfileNameBox.Text = profile.Name;
            AppList.ItemsSource = profile.Apps;
        }
        finally
        {
            _suppressNameSync = false;
        }
    }

    private void ProfileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        BindSelectedProfile(SelectedProfile);
    }

    private void ProfileNameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressNameSync || SelectedProfile is null)
        {
            return;
        }

        SelectedProfile.Name = ProfileNameBox.Text;
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        var profile = new ProfileViewModel
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"组合 {_profiles.Count + 1}",
        };
        _profiles.Add(profile);
        ProfileList.SelectedItem = profile;
        SetStatus("已新建组合，记得保存并同步右键菜单。");
    }

    private void RemoveProfile_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is null)
        {
            return;
        }

        var index = ProfileList.SelectedIndex;
        _profiles.Remove(SelectedProfile);
        if (_profiles.Count == 0)
        {
            BindSelectedProfile(null);
        }
        else
        {
            ProfileList.SelectedIndex = Math.Clamp(index, 0, _profiles.Count - 1);
        }

        SetStatus("已删除组合，记得保存并同步右键菜单。");
    }

    private void MoveProfileUp_Click(object sender, RoutedEventArgs e) => MoveSelected(_profiles, ProfileList, -1);

    private void MoveProfileDown_Click(object sender, RoutedEventArgs e) => MoveSelected(_profiles, ProfileList, 1);

    private void AddApp_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is null)
        {
            MessageBox.Show(this, "请先选择或新建一个启动组合。", "Wake All", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new AddAppDialog(SelectedProfile.Apps.Select(a => (a.Path, a.Arguments)))
        {
            Owner = this,
        };

        if (dialog.ShowDialog() != true || dialog.SelectedApps.Count == 0)
        {
            return;
        }

        var added = 0;
        foreach (var app in dialog.SelectedApps)
        {
            if (SelectedProfile.Apps.Any(a =>
                    string.Equals(a.Path, app.Path, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(a.Arguments ?? string.Empty, app.Arguments ?? string.Empty, StringComparison.Ordinal)))
            {
                continue;
            }

            SelectedProfile.Apps.Add(new AppItemViewModel
            {
                Name = app.Name,
                Path = app.Path,
                Arguments = app.Arguments ?? string.Empty,
                AllowRelaunch = false,
            });
            added++;
        }

        SetStatus(added > 0
            ? $"已添加 {added} 个软件，记得保存并同步右键菜单。"
            : "所选软件已在组合中。");
    }

    private void RemoveApp_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is null || SelectedApp is null)
        {
            return;
        }

        SelectedProfile.Apps.Remove(SelectedApp);
        SetStatus("已移除软件，记得保存并同步右键菜单。");
    }

    private void MoveAppUp_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is null)
        {
            return;
        }

        MoveSelected(SelectedProfile.Apps, AppList, -1);
    }

    private void MoveAppDown_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is null)
        {
            return;
        }

        MoveSelected(SelectedProfile.Apps, AppList, 1);
    }

    private void SaveAndSync_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var config = ToConfig();
            ConfigStore.Save(config);

            var exePath = ResolveExecutablePath();
            ShellMenuService.Sync(config, exePath);

            SetStatus($"已保存到 {ConfigStore.ConfigPath}，并同步桌面右键菜单。");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
            SetStatus("保存失败。");
        }
    }

    private static string ResolveExecutablePath()
    {
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath)
            && string.Equals(Path.GetFileNameWithoutExtension(processPath), "WakeAll", StringComparison.OrdinalIgnoreCase))
        {
            return processPath;
        }

        return Path.Combine(AppContext.BaseDirectory, "WakeAll.exe");
    }

    private void LaunchCurrent_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is null)
        {
            MessageBox.Show(this, "请先选择一个启动组合。", "Wake All", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        LaunchService.LaunchProfile(SelectedProfile.ToModel());
        SetStatus($"已启动组合「{SelectedProfile.Name}」。");
    }

    private void UninstallMenu_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ShellMenuService.Uninstall();
            SetStatus("已卸载桌面右键菜单（配置文件未删除）。");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "卸载失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void MoveSelected<T>(ObservableCollection<T> items, ListBox listBox, int delta)
    {
        var index = listBox.SelectedIndex;
        if (index < 0)
        {
            return;
        }

        var newIndex = index + delta;
        if (newIndex < 0 || newIndex >= items.Count)
        {
            return;
        }

        items.Move(index, newIndex);
        listBox.SelectedIndex = newIndex;
    }

    private void SetStatus(string message)
    {
        StatusText.Text = message;
    }
}

public sealed class ProfileViewModel : INotifyPropertyChanged
{
    private string _name = "新组合";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
            {
                return;
            }

            _name = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<AppItemViewModel> Apps { get; } = [];

    public static ProfileViewModel FromModel(LaunchProfile profile)
    {
        var vm = new ProfileViewModel
        {
            Id = profile.Id,
            Name = profile.Name,
        };

        foreach (var app in profile.Apps)
        {
            vm.Apps.Add(AppItemViewModel.FromModel(app));
        }

        return vm;
    }

    public LaunchProfile ToModel()
    {
        return new LaunchProfile
        {
            Id = Id,
            Name = string.IsNullOrWhiteSpace(Name) ? "未命名组合" : Name.Trim(),
            Apps = Apps.Select(a => a.ToModel()).ToList(),
        };
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class AppItemViewModel : INotifyPropertyChanged
{
    private bool _allowRelaunch;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string Arguments { get; set; } = string.Empty;

    public bool AllowRelaunch
    {
        get => _allowRelaunch;
        set
        {
            if (_allowRelaunch == value)
            {
                return;
            }

            _allowRelaunch = value;
            OnPropertyChanged();
        }
    }

    public string DisplayName => LaunchApp.ResolveDisplayName(Name, Path);

    public static AppItemViewModel FromModel(LaunchApp app)
    {
        return new AppItemViewModel
        {
            Name = app.Name,
            Path = app.Path,
            Arguments = app.Arguments,
            AllowRelaunch = app.AllowRelaunch,
        };
    }

    public LaunchApp ToModel()
    {
        return new LaunchApp
        {
            Name = Name ?? string.Empty,
            Path = Path,
            Arguments = Arguments ?? string.Empty,
            AllowRelaunch = AllowRelaunch,
        };
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
