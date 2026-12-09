using GlassDesk.Services;

static class FileOperationTests
{
    public static async Task RunAsync()
    {
        string root = Path.Combine(Path.GetTempPath(), "GlassDesk.Tests", Guid.NewGuid().ToString("N"));
        string source = Path.Combine(root, "source");
        string destination = Path.Combine(root, "destination");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(destination);
        string file = Path.Combine(source, "notes.txt");
        await File.WriteAllTextAsync(file, "test");

        try
        {
            var service = new FileOperationService();
            IReadOnlyList<MovePreview> preview = service.Preview([file], destination);
            Assert(preview.Count == 1 && File.Exists(file), "preview should not change the source");

            MoveResult moved = await service.MoveAsync(preview);
            string movedPath = Path.Combine(destination, "notes.txt");
            Assert(moved.Completed.Count == 1 && File.Exists(movedPath), "confirmed move should reach destination");

            int undone = await service.UndoLastAsync();
            Assert(undone == 1 && File.Exists(file) && !File.Exists(movedPath), "undo should restore the original path");

            Directory.CreateDirectory(Path.Combine(source, "child"));
            IReadOnlyList<MovePreview> recursivePreview = service.Preview([source], Path.Combine(source, "child"));
            Assert(recursivePreview.Count == 0, "a directory cannot be moved into its own child");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
