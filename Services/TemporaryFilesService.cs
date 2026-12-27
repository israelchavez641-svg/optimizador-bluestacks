using System.Text.Json;
namespace Optimizador.Services;
public static class TemporaryFilesService
{
    private static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OptimizadorBlueStacks", "TemporaryBackups");
    public static string Clean(string config)
    {
        if (WindowsServices.BlueStacksRunning()) throw new IOException("Cierre BlueStacks antes de limpiar.");
        var folders = new[]
        {
            (Path.Combine(Path.GetDirectoryName(Path.GetFullPath(config))!, "Logs"), "*.log"),
            (Path.Combine(Path.GetTempPath(), "BlueStacks"), "*.tmp")
        };
        var destination = Path.Combine(Root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(destination);
        var moved = new Dictionary<string,string>();
        foreach (var (folder, pattern) in folders)
        {
            if (!Directory.Exists(folder) || (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) continue;
            foreach (var file in Directory.EnumerateFiles(folder, pattern, SearchOption.TopDirectoryOnly))
            {
                var info = new FileInfo(file);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0 || info.LastWriteTimeUtc > DateTime.UtcNow.AddDays(-7)) continue;
                var target = Path.Combine(destination, Guid.NewGuid().ToString("N") + info.Extension);
                try
                {
                    moved[target] = file;
                    File.WriteAllText(Path.Combine(destination, "manifest.json"), JsonSerializer.Serialize(moved));
                    File.Move(file, target);
                }
                catch (IOException) { moved.Remove(target); }
            }
        }
        File.WriteAllText(Path.Combine(destination, "manifest.json"), JsonSerializer.Serialize(moved));
        return $"Archivos temporales archivados: {moved.Count}. Copia: {destination}";
    }
    public static string RestoreLatest()
    {
        if (WindowsServices.BlueStacksRunning()) throw new IOException("Cierre BlueStacks antes de restaurar.");
        if (!Directory.Exists(Root)) throw new IOException("No hay copias temporales.");
        var manifest = Directory.EnumerateFiles(Root, "manifest.json", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault() ?? throw new IOException("No hay copias temporales.");
        var map = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(manifest)) ?? [];
        int count = 0;
        foreach (var (source, target) in map.ToArray())
        {
            if (!File.Exists(source) || File.Exists(target) || !Directory.Exists(Path.GetDirectoryName(target))) continue;
            File.Move(source, target); map.Remove(source); count++;
            File.WriteAllText(manifest, JsonSerializer.Serialize(map));
        }
        return $"Archivos restaurados: {count}.";
    }
}
