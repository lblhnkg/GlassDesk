using System.Collections.Generic;
using System;
using System.Linq;

namespace GlassDesk.Models;

public sealed class GlassDeskSettings
{
    public string? FolderPath { get; set; }
    public double Width { get; set; } = 360;
    public double Height { get; set; } = 260;
    public double Left { get; set; } = 120;
    public double Top { get; set; } = 120;
    public int StackPreviewCount { get; set; } = 4;
    public bool IsExpanded { get; set; }
    public bool HasSeenGuide { get; set; }
    public List<string> RecentFolders { get; set; } = [];

    public void Normalize()
    {
        Width = double.IsFinite(Width) ? Math.Clamp(Width, 240, 2400) : 360;
        Height = double.IsFinite(Height) ? Math.Clamp(Height, 180, 1800) : 260;
        Left = double.IsFinite(Left) ? Math.Clamp(Left, -16000, 16000) : 120;
        Top = double.IsFinite(Top) ? Math.Clamp(Top, -16000, 16000) : 120;
        StackPreviewCount = StackPreviewCount >= 9 ? 9 : 4;
        RecentFolders ??= [];
        RecentFolders = RecentFolders
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(8)
            .ToList();
    }
}
