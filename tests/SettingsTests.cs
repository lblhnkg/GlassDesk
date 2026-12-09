using GlassDesk.Models;

static class SettingsTests
{
    public static void Run()
    {
        var settings = new GlassDeskSettings
        {
            Width = 10,
            Height = 9999,
            StackPreviewCount = 12,
            RecentFolders = [" C:\\A ", "C:\\A", "", "C:\\B"]
        };
        settings.Normalize();
        Assert(settings.Width == 240, "width should use the minimum bound");
        Assert(settings.Height == 1800, "height should use the maximum bound");
        Assert(settings.StackPreviewCount == 9, "stack preview should normalize to nine");
        Assert(settings.RecentFolders.Count == 2, "recent folders should remove blanks and duplicates");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
