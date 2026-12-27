using System.Text.Json;
using Microsoft.Win32;
using Optimizador.Models;

namespace Optimizador.Services;
public static class BackupService
{
    private const string GpuKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
    public static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OptimizadorBlueStacks", "Backups");
    public static string? ActiveScheme()
    {
        var text = WindowsServices.Run("powercfg.exe", "/getactivescheme");
        return System.Text.RegularExpressions.Regex.Match(text, @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}").Value is { Length: > 0 } id ? id : null;
    }
    public static BackupInfo Create(string config, string? gpuPath = null)
    {
        var directory = Path.Combine(Root, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(directory);
        if (File.Exists(config)) File.Copy(config, Path.Combine(directory, "bluestacks.conf"));
        string? gpuValue = null;
        if (gpuPath != null)
        {
            using var key = Registry.CurrentUser.OpenSubKey(GpuKey);
            gpuValue = key?.GetValue(gpuPath) as string;
        }
        var info = new BackupInfo(directory, config, DateTime.Now, ActiveScheme(), gpuPath, gpuValue);
        File.WriteAllText(Path.Combine(directory, "backup.json"), JsonSerializer.Serialize(info));
        return info;
    }
    public static void SetGpu(string executable)
    {
        if (!File.Exists(executable) || !Path.GetFileName(executable).Equals("HD-Player.exe", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Seleccione HD-Player.exe.");
        using var key = Registry.CurrentUser.CreateSubKey(GpuKey);
        key.SetValue(executable, "GpuPreference=2;", RegistryValueKind.String);
    }
    public static void Restore(BackupInfo info)
    {
        if (WindowsServices.BlueStacksRunning()) throw new IOException("Cierre BlueStacks antes de restaurar.");
        var file = Path.Combine(info.Directory, "bluestacks.conf");
        if (File.Exists(file)) File.Copy(file, info.ConfigPath, true);
        if (info.GpuPath != null)
        {
            using var key = Registry.CurrentUser.CreateSubKey(GpuKey);
            if (info.GpuValue == null) key.DeleteValue(info.GpuPath, false);
            else key.SetValue(info.GpuPath, info.GpuValue, RegistryValueKind.String);
        }
        if (info.PowerScheme != null) WindowsServices.Run("powercfg.exe", "/setactive", info.PowerScheme);
    }
    public static List<BackupInfo> List()
    {
        if (!Directory.Exists(Root)) return [];
        var result = new List<BackupInfo>();
        foreach (var file in Directory.EnumerateFiles(Root, "backup.json", SearchOption.AllDirectories))
            try { if (JsonSerializer.Deserialize<BackupInfo>(File.ReadAllText(file)) is { } item) result.Add(item); } catch (Exception) { }
        return result.OrderByDescending(x => x.Created).ToList();
    }
}
