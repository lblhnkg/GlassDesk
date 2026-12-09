using System;
using System.IO;
using System.Threading;

namespace GlassDesk.Services;

public sealed class FolderWatchService : IDisposable
{
    private readonly object _gate = new();
    private Timer? _debounce;
    private FileSystemWatcher? _watcher;
    private Action? _onChanged;

    public void Watch(string folderPath, Action onChanged)
    {
        DisposeWatcher();
        if (!Directory.Exists(folderPath))
        {
            return;
        }

        _onChanged = onChanged;
        _watcher = new FileSystemWatcher(folderPath)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
        };
        _watcher.Created += Watcher_Changed;
        _watcher.Deleted += Watcher_Changed;
        _watcher.Changed += Watcher_Changed;
        _watcher.Renamed += Watcher_Renamed;
        _watcher.Error += Watcher_Error;
        _watcher.EnableRaisingEvents = true;
    }

    private void Watcher_Changed(object sender, FileSystemEventArgs e) => ScheduleRefresh();
    private void Watcher_Renamed(object sender, RenamedEventArgs e) => ScheduleRefresh();
    private void Watcher_Error(object sender, ErrorEventArgs e) => ScheduleRefresh();

    private void ScheduleRefresh()
    {
        lock (_gate)
        {
            _debounce ??= new Timer(_ => _onChanged?.Invoke(), null, Timeout.Infinite, Timeout.Infinite);
            _debounce.Change(300, Timeout.Infinite);
        }
    }

    private void DisposeWatcher()
    {
        _watcher?.Dispose();
        _watcher = null;
        _debounce?.Dispose();
        _debounce = null;
    }

    public void Dispose()
    {
        DisposeWatcher();
        _onChanged = null;
    }
}
