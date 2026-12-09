using System;

namespace GlassDesk.Models;

public sealed record FileItem(
    string Name,
    string FullPath,
    bool IsDirectory,
    string Extension,
    DateTimeOffset LastWriteTime,
    long Length);
