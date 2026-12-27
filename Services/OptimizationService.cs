using System.Text.RegularExpressions;
using Optimizador.Core;
using Optimizador.Models;

namespace Optimizador.Services;
public static class OptimizationService
{
    private static readonly HashSet<string> AdvancedNames = new(StringComparer.Ordinal)
    {
        "fb_width", "fb_height", "dpi", "graphics_engine", "graphics_renderer",
        "astc", "astc_textures", "device_profile", "device_name", "device_manufacturer", "device_model"
    };
    public static Dictionary<string,string> AdvancedKeys(string path, string instance)
    {
        var prefix = "bst.instance." + instance + ".";
        return ConfigDocument.Load(path).Values().Where(k =>
            (k.Key.StartsWith(prefix, StringComparison.Ordinal) && AdvancedNames.Contains(k.Key[prefix.Length..])) ||
            (k.Key.StartsWith("bst.", StringComparison.Ordinal) && AdvancedNames.Contains(k.Key[4..])))
            .ToDictionary(k => k.Key, k => k.Value);
    }
    public static List<InstanceInfo> Instances(string path)
    {
        var values = ConfigDocument.Load(path).Values();
        var names = values.Keys.Select(k => Regex.Match(k, @"^bst\.instance\.([^.]+)\."))
            .Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().Order().ToList();
        return names.Select(n => new InstanceInfo(n, values.Where(k => k.Key.StartsWith("bst.instance." + n + ".", StringComparison.Ordinal))
            .ToDictionary(k => k.Key, k => k.Value))).ToList();
    }
    public static List<Difference> Preview(string path, string instance, int cores, int ram, int fps, bool automatic = false)
    {
        if (!Regex.IsMatch(instance, @"^[\w]+$") || cores < 1 || cores > 64 || ram < 1024 || ram > 65536 || fps is not (60 or 90 or 120 or 240))
            throw new ArgumentException("Valores de configuración inválidos.");
        var values = ConfigDocument.Load(path).Values();
        var changes = new List<Difference>();
        var prefix = "bst.instance." + instance + ".";
        void Add(string key, string value)
        {
            if (values.TryGetValue(key, out var current) && current != value) changes.Add(new(key, current, value));
        }
        Add(prefix + "cpu", cores.ToString());
        Add(prefix + "ram", ram.ToString());
        Add(prefix + "max_fps", fps.ToString());
        Add(prefix + "enable_high_fps", fps > 60 ? "1" : "0");
        Add(prefix + "enable_vsync", "0");
        Add("bst.enable_high_fps", fps > 60 ? "1" : "0");
        if (automatic && DisplayService.PrimaryMode() is { } display && display.Width > 0 && display.Height > 0)
        {
            double scale = Math.Min(1, Math.Min(1920.0 / display.Width, 1080.0 / display.Height));
            string width = (Math.Max(2, (int)(display.Width * scale) / 2 * 2)).ToString();
            string height = (Math.Max(2, (int)(display.Height * scale) / 2 * 2)).ToString();
            foreach (var scope in new[] { prefix, "bst." })
            {
                Add(scope + "fb_width", width);
                Add(scope + "fb_height", height);
                Add(scope + "dpi", display.Width >= 1920 ? "240" : "160");
            }
        }
        return changes;
    }
    public static BackupInfo Apply(string path, List<Difference> preview)
    {
        if (WindowsServices.BlueStacksRunning()) throw new IOException("Cierre BlueStacks completamente antes de aplicar cambios.");
        if (preview.Count == 0) throw new IOException("No hay cambios.");
        var doc = ConfigDocument.Load(path);
        var values = doc.Values();
        if (preview.Any(d => !values.TryGetValue(d.Key, out var v) || v != d.Current))
            throw new IOException("La configuración cambió. Genere otra vista previa.");
        var updated = doc.Update(preview.ToDictionary(d => d.Key, d => d.Next));
        var backup = BackupService.Create(path);
        ConfigDocument.Save(path, updated);
        return backup;
    }
}
