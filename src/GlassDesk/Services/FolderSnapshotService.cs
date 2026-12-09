using GlassDesk.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GlassDesk.Services;

public sealed class FolderSnapshotService
{
    public Task<IReadOnlyList<FileItem>> ReadAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<FileItem>>(() =>
        {
            if (!Directory.Exists(folderPath))
            {
                return Array.Empty<FileItem>();
            }

            var result = new List<FileItem>();
            foreach (string path in Directory.EnumerateFileSystemEntries(folderPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    bool directory = Directory.Exists(path);
                    FileInfo? file = directory ? null : new FileInfo(path);
                    result.Add(new FileItem(
                        Path.GetFileName(path),
                        path,
                        directory,
                        directory ? string.Empty : Path.GetExtension(path),
                        directory ? Directory.GetLastWriteTimeUtc(path) : file!.LastWriteTimeUtc,
                        directory ? 0 : file!.Length));
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }

            return result
                .OrderByDescending(item => item.IsDirectory)
                .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
        }, cancellationToken);
    }
}
