using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace GlassDesk.Services;

public sealed record MovePreview(string SourcePath, string DestinationPath, bool IsDirectory);
public sealed record MoveResult(IReadOnlyList<MovePreview> Completed, IReadOnlyList<string> Skipped);

public sealed class FileOperationService
{
    private readonly Stack<IReadOnlyList<MovePreview>> _history = new();

    public IReadOnlyList<MovePreview> Preview(IEnumerable<string> sourcePaths, string destinationFolder)
    {
        string destination = Path.GetFullPath(destinationFolder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string[] sources = sourcePaths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return sources
            .Where(path => File.Exists(path) && !Path.GetFullPath(path).Equals(Path.GetFullPath(destinationFolder), StringComparison.OrdinalIgnoreCase))
            .Select(path => new MovePreview(path, Path.Combine(destinationFolder, Path.GetFileName(path)), false))
            .Concat(sources.Where(path => Directory.Exists(path) &&
                    !Path.GetFullPath(path).Equals(Path.GetFullPath(destinationFolder), StringComparison.OrdinalIgnoreCase) &&
                    !destination.StartsWith(Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                .Select(path => new MovePreview(path, Path.Combine(destinationFolder, Path.GetFileName(path)), true)))
            .ToArray();
    }

    public Task<MoveResult> MoveAsync(IReadOnlyList<MovePreview> previews)
    {
        return Task.Run(() =>
        {
            var completed = new List<MovePreview>();
            var skipped = new List<string>();
            foreach (MovePreview preview in previews)
            {
                if (File.Exists(preview.DestinationPath) || Directory.Exists(preview.DestinationPath) ||
                    !File.Exists(preview.SourcePath) && !Directory.Exists(preview.SourcePath))
                {
                    skipped.Add(preview.SourcePath);
                    continue;
                }

                try
                {
                    if (preview.IsDirectory) Directory.Move(preview.SourcePath, preview.DestinationPath);
                    else File.Move(preview.SourcePath, preview.DestinationPath);
                    completed.Add(preview);
                }
                catch (IOException) { skipped.Add(preview.SourcePath); }
                catch (UnauthorizedAccessException) { skipped.Add(preview.SourcePath); }
            }

            if (completed.Count > 0)
            {
                lock (_history) _history.Push(completed);
            }
            return new MoveResult(completed, skipped);
        });
    }

    public Task<int> UndoLastAsync()
    {
        return Task.Run(() =>
        {
            IReadOnlyList<MovePreview>? moves;
            lock (_history) moves = _history.Count == 0 ? null : _history.Pop();
            if (moves is null) return 0;

            int undone = 0;
            var remaining = new List<MovePreview>();
            foreach (MovePreview move in moves.Reverse())
            {
                try
                {
                    if (move.IsDirectory && Directory.Exists(move.DestinationPath))
                    {
                        Directory.Move(move.DestinationPath, move.SourcePath);
                        undone++;
                    }
                    else if (!move.IsDirectory && File.Exists(move.DestinationPath))
                    {
                        File.Move(move.DestinationPath, move.SourcePath);
                        undone++;
                    }
                    else
                    {
                        remaining.Add(move);
                    }
                }
                catch (IOException) { remaining.Add(move); }
                catch (UnauthorizedAccessException) { remaining.Add(move); }
            }

            if (remaining.Count > 0)
            {
                lock (_history) _history.Push(remaining);
            }
            return undone;
        });
    }
}
