using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using WakeAll.Models;
using WakeAll.Services;

namespace WakeAll;

public partial class AddAppDialog : Window
{
    private readonly HashSet<string> _existingKeys;
    private readonly List<AppChoiceViewModel> _allApps = [];
    private readonly ObservableCollection<AppChoiceViewModel> _visibleApps = [];
    private CancellationTokenSource? _iconLoadCts;

    public AddAppDialog(IEnumerable<(string Path, string Arguments)> existingApps)
    {
        InitializeComponent();
        _existingKeys = existingApps
            .Select(ToKey)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        AppList.ItemsSource = _visibleApps;
        Loaded += AddAppDialog_Loaded;
        Closed += (_, _) => _iconLoadCts?.Cancel();
    }

    public IReadOnlyList<InstalledAppInfo> SelectedApps { get; private set; } = [];

    private async void AddAppDialog_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= AddAppDialog_Loaded;
        OkButton.IsEnabled = false;

        try
        {
            var apps = await Task.Run(() => InstalledAppsService.GetInstalledApps()).ConfigureAwait(true);
            _allApps.Clear();
            foreach (var app in apps)
            {
                var alreadyAdded = _existingKeys.Contains(ToKey(app.Path, app.Arguments));
                _allApps.Add(new AppChoiceViewModel(app)
                {
                    IsSelected = alreadyAdded,
                    IsEnabled = !alreadyAdded,
                });
            }

            ApplyFilter();
            StatusText.Text = _allApps.Count == 0
                ? "未找到开始菜单软件，可使用「浏览其他文件…」。"
                : $"共 {_allApps.Count} 个软件，勾选后点击添加。";

            _ = LoadIconsAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"扫描失败：{ex.Message}";
        }
        finally
        {
            OkButton.IsEnabled = true;
            SearchBox.Focus();
        }
    }

    private async Task LoadIconsAsync()
    {
        _iconLoadCts?.Cancel();
        _iconLoadCts = new CancellationTokenSource();
        var token = _iconLoadCts.Token;

        try
        {
            foreach (var vm in _allApps)
            {
                token.ThrowIfCancellationRequested();
                var iconPath = string.IsNullOrWhiteSpace(vm.App.IconPath) ? vm.App.Path : vm.App.IconPath;
                var icon = await Task.Run(() => ShellIconService.GetIcon(iconPath), token).ConfigureAwait(true);
                if (icon is not null)
                {
                    vm.Icon = icon;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Dialog closed while icons were still loading.
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var query = SearchBox.Text.Trim();
        _visibleApps.Clear();

        IEnumerable<AppChoiceViewModel> filtered = _allApps;
        if (!string.IsNullOrEmpty(query))
        {
            filtered = _allApps.Where(a =>
                a.App.SearchText.Contains(query, StringComparison.CurrentCultureIgnoreCase));
        }

        foreach (var app in filtered)
        {
            _visibleApps.Add(app);
        }
    }

    private void BrowseFiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择要加入组合的软件",
            Filter = "可执行文件或快捷方式 (*.exe;*.lnk)|*.exe;*.lnk|所有文件 (*.*)|*.*",
            Multiselect = true,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var browsed = dialog.FileNames
            .Select(path => new InstalledAppInfo
            {
                Name = LaunchApp.ResolveDisplayName(null, path),
                Path = path,
                Arguments = string.Empty,
            })
            .ToList();

        if (browsed.Count == 0)
        {
            return;
        }

        SelectedApps = browsed;
        DialogResult = true;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        SelectedApps = _allApps
            .Where(a => a.IsEnabled && a.IsSelected)
            .Select(a => a.App)
            .ToList();

        if (SelectedApps.Count == 0)
        {
            MessageBox.Show(this, "请先勾选要添加的软件。", "Wake All", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private static string ToKey((string Path, string Arguments) app) => ToKey(app.Path, app.Arguments);

    private static string ToKey(string path, string arguments) => $"{path}\0{arguments}";
}

public sealed class AppChoiceViewModel : INotifyPropertyChanged
{
    private bool _isSelected;
    private bool _isEnabled = true;
    private ImageSource? _icon;

    public AppChoiceViewModel(InstalledAppInfo app)
    {
        App = app;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public InstalledAppInfo App { get; }

    public string Name => App.Name;

    public string Path => App.Path;

    public ImageSource? Icon
    {
        get => _icon;
        set
        {
            if (ReferenceEquals(_icon, value))
            {
                return;
            }

            _icon = value;
            OnPropertyChanged();
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
            {
                return;
            }

            _isEnabled = value;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
