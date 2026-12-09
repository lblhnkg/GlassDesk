using GlassDesk.Models;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace GlassDesk.Services;

public sealed class SettingsStore
{
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlassDesk",
        "settings.json");

    public async Task<GlassDeskSettings> LoadAsync()
    {
        try
        {
            if (File.Exists(_path))
            {
                await using FileStream stream = File.OpenRead(_path);
                GlassDeskSettings settings = await JsonSerializer.DeserializeAsync<GlassDeskSettings>(stream)
                    ?? new GlassDeskSettings();
                settings.Normalize();
                return settings;
            }
        }
        catch
        {
        }

        return new GlassDeskSettings();
    }

    public async Task SaveAsync(GlassDeskSettings settings)
    {
        string? directory = Path.GetDirectoryName(_path);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _path + ".tmp";
        await using (FileStream stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, settings, new JsonSerializerOptions { WriteIndented = true });
            await stream.FlushAsync();
        }

        File.Move(tempPath, _path, overwrite: true);
    }
}
