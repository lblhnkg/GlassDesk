using GlassDesk.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GlassDesk.Core;

public sealed record FolderLayoutResult(
    IReadOnlyList<FileItem> VisibleItems,
    IReadOnlyList<FileItem> OverflowItems,
    int StackPreviewCount,
    int Columns,
    int Rows);

public static class FolderLayoutEngine
{
    public static FolderLayoutResult Calculate(
        IReadOnlyList<FileItem> items,
        double width,
        double height,
        bool expanded,
        int preferredStackPreviewCount = 4)
    {
        const double cellWidth = 82;
        const double cellHeight = 84;
        const double chromeWidth = 28;
        const double chromeHeight = 54;

        int columns = Math.Max(1, (int)Math.Floor(Math.Max(1, width - chromeWidth) / cellWidth));
        int rows = Math.Max(1, (int)Math.Floor(Math.Max(1, height - chromeHeight) / cellHeight));
        if (!expanded)
        {
            columns = Math.Min(columns, 2);
            rows = Math.Min(rows, 2);
        }

        int capacity = Math.Max(1, columns * rows);
        int visibleCount = Math.Min(capacity, items.Count);
        int overflowCount = Math.Max(0, items.Count - visibleCount);
        int stackPreviewCount = overflowCount == 0
            ? 0
            : (preferredStackPreviewCount >= 9 && overflowCount >= 9 ? 9 : 4);

        return new FolderLayoutResult(
            items.Take(visibleCount).ToArray(),
            items.Skip(visibleCount).ToArray(),
            stackPreviewCount,
            columns,
            rows);
    }
}
