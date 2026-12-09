using GlassDesk.Core;
using GlassDesk.Models;

static class LayoutTests
{
    public static void Run()
    {
        FileItem[] items = Enumerable.Range(0, 20)
            .Select(index => new FileItem($"Item {index}", $"C:\\Item {index}", false, ".txt", DateTimeOffset.UtcNow, 0))
            .ToArray();

        FolderLayoutResult compact = FolderLayoutEngine.Calculate(items, 360, 260, expanded: false, preferredStackPreviewCount: 4);
        Assert(compact.VisibleItems.Count == 4, "compact capacity should be 4");
        Assert(compact.OverflowItems.Count == 16, "compact overflow should retain remaining items");
        Assert(compact.StackPreviewCount == 4, "compact stack should use four previews");

        FolderLayoutResult expanded = FolderLayoutEngine.Calculate(items, 360, 260, expanded: true, preferredStackPreviewCount: 9);
        Assert(expanded.VisibleItems.Count == 8, "expanded capacity should follow container geometry");
        Assert(expanded.OverflowItems.Count == 12, "expanded overflow should retain remaining items");
        Assert(expanded.StackPreviewCount == 9, "large overflow should allow nine previews");

        FolderLayoutResult full = FolderLayoutEngine.Calculate(items.Take(8).ToArray(), 360, 260, expanded: true, preferredStackPreviewCount: 9);
        Assert(full.StackPreviewCount == 0, "no overflow should hide stack preview");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
