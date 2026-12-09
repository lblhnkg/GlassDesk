using GlassDesk.Core;
using GlassDesk.Models;
using GlassDesk.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace GlassDesk;

public sealed partial class MainWindow : Window
{
    private readonly ObservableCollection<DisplayFileItem> _visibleItems = [];
    private readonly FolderSnapshotService _folderSnapshotService = new();
    private readonly SettingsStore _settingsStore = new();
    private readonly FolderWatchService _folderWatchService = new();
    private readonly FileOperationService _fileOperationService = new();
    private GlassDeskSettings _settings = new();
    private IReadOnlyList<FileItem> _allItems = [];
    private bool _resizing;
    private bool _showOverflow;
    private Point _resizeStart;
    private Windows.Graphics.SizeInt32 _resizeBounds;
    private IntPtr _hwnd;

    public MainWindow()
    {
        InitializeComponent();
        _hwnd = WindowNative.GetWindowHandle(this);
        WindowTransparency.Prepare(this);
        ItemsGrid.ItemsSource = _visibleItems;
        Activated += MainWindow_Activated;
        Closed += MainWindow_Closed;
        Root.DoubleTapped += Root_DoubleTapped;
    }

    private async void MainWindow_Activated(object sender, WindowActivatedEventArgs args)
    {
        Activated -= MainWindow_Activated;
        _settings = await _settingsStore.LoadAsync();
        AppWindow.Resize(new Windows.Graphics.SizeInt32((int)_settings.Width, (int)_settings.Height));
        AppWindow.Move(new Windows.Graphics.PointInt32((int)_settings.Left, (int)_settings.Top));
        if (!string.IsNullOrWhiteSpace(_settings.FolderPath) && Directory.Exists(_settings.FolderPath))
        {
            await LoadFolderAsync(_settings.FolderPath);
        }
        else
        {
            FolderTitle.Text = "GlassDesk";
            SetDemoItems();
        }

        if (!_settings.HasSeenGuide)
        {
            await ShowGuideAsync(firstRun: true);
        }
    }

    private async void ChooseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, _hwnd);
        Windows.Storage.StorageFolder? folder = await picker.PickSingleFolderAsync();
        if (folder is not null)
        {
            await LoadFolderAsync(folder.Path);
        }
    }

    private async void GuideButton_Click(object sender, RoutedEventArgs e)
    {
        await ShowGuideAsync(firstRun: false);
    }

    private async Task ShowGuideAsync(bool firstRun)
    {
        var content = new StackPanel { Spacing = 10 };
        content.Children.Add(new TextBlock
        {
            Text = "GlassDesk 是一个桌面文件收纳容器。先选择一个文件夹，容器会显示其中的直接子项。",
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new TextBlock
        {
            Text = "• 点击“＋”选择或更换文件夹\n• 拖动右下角调整容器大小\n• 双击容器或点击“−”展开/收起\n• 空间不足时点击左下角叠放入口查看全部项目\n• 从资源管理器拖入文件，确认后会移动到当前文件夹\n• 顶部“↶”可以撤销最近一次收纳",
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new TextBlock
        {
            Text = "文件移动会先显示确认框；取消不会修改文件。当前版本只处理当前文件夹的直接子项。",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.75
        });

        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            Title = firstRun ? "欢迎使用 GlassDesk" : "GlassDesk 使用引导",
            Content = content,
            PrimaryButtonText = firstRun ? "开始使用" : "知道了",
            CloseButtonText = firstRun ? null : "关闭",
            DefaultButton = ContentDialogButton.Primary
        };
        await dialog.ShowAsync();
        if (firstRun && !_settings.HasSeenGuide)
        {
            _settings.HasSeenGuide = true;
            await _settingsStore.SaveAsync(_settings);
        }
    }

    private async Task LoadFolderAsync(string path)
    {
        _settings.FolderPath = path;
        _settings.RecentFolders.Remove(path);
        _settings.RecentFolders.Insert(0, path);
        _settings.RecentFolders = _settings.RecentFolders.Take(8).ToList();
        FolderTitle.Text = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } name
            ? name
            : path;
        _allItems = await _folderSnapshotService.ReadAsync(path);
        _showOverflow = false;
        _folderWatchService.Watch(path, () => _ = DispatcherQueue.TryEnqueue(async () => await RefreshFolderAsync()));
        RenderItems();
        await _settingsStore.SaveAsync(_settings);
    }

    private async Task RefreshFolderAsync()
    {
        if (!string.IsNullOrWhiteSpace(_settings.FolderPath) && Directory.Exists(_settings.FolderPath))
        {
            _allItems = await _folderSnapshotService.ReadAsync(_settings.FolderPath);
            RenderItems();
        }
    }

    private void SetDemoItems()
    {
        _allItems = Enumerable.Range(1, 11)
            .Select(index => new FileItem($"示例 {index}", string.Empty, false, ".demo", DateTimeOffset.Now, 0))
            .ToArray();
        RenderItems();
    }

    private void RenderItems()
    {
        var layout = FolderLayoutEngine.Calculate(
            _allItems,
            Math.Max(1, AppWindow.Size.Width),
            Math.Max(1, AppWindow.Size.Height),
            _settings.IsExpanded,
            _settings.StackPreviewCount);
        _visibleItems.Clear();
        IReadOnlyList<FileItem> items = _showOverflow ? _allItems : layout.VisibleItems;
        foreach (FileItem item in items)
        {
            _visibleItems.Add(new DisplayFileItem(item));
        }

        _ = LoadVisibleIconsAsync();

        if (layout.OverflowItems.Count > 0)
        {
            OverflowButton.Visibility = Visibility.Visible;
            OverflowButton.Content = _showOverflow ? "收起" : $"＋{layout.OverflowItems.Count}  ·  {layout.StackPreviewCount}叠放";
        }
        else
        {
            OverflowButton.Visibility = Visibility.Collapsed;
        }
    }

    private void Root_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        ToggleExpanded();
    }

    private void CollapseButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleExpanded();
    }

    private void ToggleExpanded()
    {
        _showOverflow = false;
        _settings.IsExpanded = !_settings.IsExpanded;
        AnimateSurface(_settings.IsExpanded);
        RenderItems();
        _ = _settingsStore.SaveAsync(_settings);
    }

    private void AnimateSurface(bool expanded)
    {
        var visual = ElementCompositionPreview.GetElementVisual(Root);
        var compositor = visual.Compositor;
        var animation = compositor.CreateVector3KeyFrameAnimation();
        animation.InsertKeyFrame(0, expanded ? new Vector3(0.92f) : new Vector3(1.04f));
        animation.InsertKeyFrame(1, Vector3.One);
        animation.Duration = TimeSpan.FromMilliseconds(230);
        visual.CenterPoint = new Vector3((float)Root.ActualWidth / 2, (float)Root.ActualHeight / 2, 0);
        visual.StartAnimation("Scale", animation);
    }

    private async void OverflowButton_Click(object sender, RoutedEventArgs e)
    {
        _showOverflow = !_showOverflow;
        _settings.IsExpanded = _showOverflow;
        AnimateSurface(_showOverflow);
        RenderItems();
        await _settingsStore.SaveAsync(_settings);
    }

    private async Task LoadVisibleIconsAsync()
    {
        foreach (DisplayFileItem item in _visibleItems.Take(18).ToArray())
        {
            await item.LoadIconAsync();
        }
    }

    private async void ItemsGrid_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not DisplayFileItem item || string.IsNullOrWhiteSpace(item.FullPath))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(item.FullPath) { UseShellExecute = true });
        }
        catch
        {
        }
        await Task.CompletedTask;
    }

    private void Root_DragOver(object sender, DragEventArgs e)
    {
        bool canAccept = !string.IsNullOrWhiteSpace(_settings.FolderPath) &&
                         e.DataView.Contains(StandardDataFormats.StorageItems);
        e.AcceptedOperation = canAccept ? DataPackageOperation.Move : DataPackageOperation.None;
        DropHint.Visibility = canAccept ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Root_DragLeave(object sender, DragEventArgs e)
    {
        DropHint.Visibility = Visibility.Collapsed;
    }

    private async void Root_Drop(object sender, DragEventArgs e)
    {
        try
        {
            DataPackageView view = e.DataView;
            if (!view.Contains(StandardDataFormats.StorageItems) || string.IsNullOrWhiteSpace(_settings.FolderPath))
            {
                return;
            }

            IReadOnlyList<IStorageItem> storageItems = await view.GetStorageItemsAsync();
            IReadOnlyList<string> paths = storageItems.Select(item => item.Path).ToArray();
            IReadOnlyList<MovePreview> preview = _fileOperationService.Preview(paths, _settings.FolderPath);
            if (preview.Count == 0)
            {
                return;
            }

            var dialog = new ContentDialog
            {
                XamlRoot = Root.XamlRoot,
                Title = "确认收纳",
                Content = BuildMovePreview(preview),
                PrimaryButtonText = "移动",
                CloseButtonText = "取消",
                DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            {
                return;
            }

            MoveResult result = await _fileOperationService.MoveAsync(preview);
            UndoButton.IsEnabled = result.Completed.Count > 0;
            await RefreshFolderAsync();
        }
        finally
        {
            DropHint.Visibility = Visibility.Collapsed;
        }
    }

    private StackPanel BuildMovePreview(IReadOnlyList<MovePreview> preview)
    {
        var content = new StackPanel { Spacing = 6 };
        content.Children.Add(new TextBlock
        {
            Text = $"将 {preview.Count} 个项目移动到“{FolderTitle.Text}”？",
            TextWrapping = TextWrapping.Wrap
        });
        foreach (MovePreview item in preview.Take(8))
        {
            content.Children.Add(new TextBlock
            {
                Text = $"{Path.GetFileName(item.SourcePath)}  →  {Path.GetFileName(item.DestinationPath)}",
                TextTrimming = TextTrimming.CharacterEllipsis
            });
        }
        if (preview.Count > 8)
        {
            content.Children.Add(new TextBlock { Text = $"以及另外 {preview.Count - 8} 项…", Opacity = 0.7 });
        }
        return content;
    }

    private async void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        int undone = await _fileOperationService.UndoLastAsync();
        UndoButton.IsEnabled = false;
        if (undone > 0) await RefreshFolderAsync();
    }

    private void ResizeGrip_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _resizing = true;
        _resizeStart = e.GetCurrentPoint(null).Position;
        _resizeBounds = AppWindow.Size;
        ResizeGrip.CapturePointer(e.Pointer);
    }

    private void ResizeGrip_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_resizing)
        {
            return;
        }

        Point current = e.GetCurrentPoint(null).Position;
        int width = Math.Max(240, _resizeBounds.Width + (int)(current.X - _resizeStart.X));
        int height = Math.Max(180, _resizeBounds.Height + (int)(current.Y - _resizeStart.Y));
        AppWindow.Resize(new Windows.Graphics.SizeInt32(width, height));
        _settings.Width = width;
        _settings.Height = height;
        RenderItems();
    }

    private void ResizeGrip_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _resizing = false;
        ResizeGrip.ReleasePointerCapture(e.Pointer);
        _ = _settingsStore.SaveAsync(_settings);
    }

    private async void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        _settings.Width = AppWindow.Size.Width;
        _settings.Height = AppWindow.Size.Height;
        _settings.Left = AppWindow.Position.X;
        _settings.Top = AppWindow.Position.Y;
        _folderWatchService.Dispose();
        await _settingsStore.SaveAsync(_settings);
    }

    private sealed class DisplayFileItem(FileItem item) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public string Name => item.Name;
        public string FullPath => item.FullPath;
        public string Glyph => item.IsDirectory ? "▣" : item.Extension.ToLowerInvariant() switch
        {
            ".png" or ".jpg" or ".jpeg" or ".webp" => "▧",
            ".zip" or ".7z" or ".rar" => "▤",
            ".doc" or ".docx" or ".pdf" or ".txt" => "▱",
            _ => "·"
        };

        private BitmapImage? _icon;
        public BitmapImage? Icon
        {
            get => _icon;
            private set
            {
                _icon = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
            }
        }

        public async Task LoadIconAsync()
        {
            if (string.IsNullOrWhiteSpace(FullPath) || Icon is not null) return;
            try
            {
                StorageItemThumbnail? thumbnail;
                if (item.IsDirectory)
                {
                    StorageFolder folder = await StorageFolder.GetFolderFromPathAsync(FullPath);
                    thumbnail = await folder.GetThumbnailAsync(ThumbnailMode.SingleItem, 48);
                }
                else
                {
                    StorageFile file = await StorageFile.GetFileFromPathAsync(FullPath);
                    thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 48);
                }
                if (thumbnail is null) return;
                var image = new BitmapImage();
                await image.SetSourceAsync(thumbnail);
                Icon = image;
            }
            catch { }
        }
    }
}
