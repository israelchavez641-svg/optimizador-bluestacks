using System.Text;
using System.Text.RegularExpressions;

namespace Optimizador.Core;
public sealed class ConfigDocument
{
    private readonly string source;
    private static readonly Regex Entry = new(@"^(?<prefix>[ \t]*(?<key>[\w.]+)[ \t]*=[ \t]*\x22)(?<value>[^\x22\r\n]*)(?<suffix>\x22[^\r\n]*)(?=\r?$)", RegexOptions.Multiline | RegexOptions.CultureInvariant);
    public ConfigDocument(string text) => source = text;
    public static ConfigDocument Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var utf8 = new UTF8Encoding(false, true);
        if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf)
            throw new InvalidDataException("El archivo tiene BOM. Se requiere UTF-8 sin BOM.");
        return new ConfigDocument(utf8.GetString(bytes));
    }
    public Dictionary<string,string> Values()
    {
        var result = new Dictionary<string,string>(StringComparer.Ordinal);
        foreach (Match m in Entry.Matches(source))
            if (!result.TryAdd(m.Groups["key"].Value, m.Groups["value"].Value))
                throw new InvalidDataException("Clave duplicada: " + m.Groups["key"].Value);
        return result;
    }
    public string Update(IReadOnlyDictionary<string,string> changes)
    {
        var values = Values();
        foreach (var (key, value) in changes)
            if (!values.ContainsKey(key) || value.IndexOfAny(['"', '\r', '\n']) >= 0)
                throw new InvalidDataException("Cambio inválido: " + key);
        return Entry.Replace(source, m => changes.TryGetValue(m.Groups["key"].Value, out var v)
            ? m.Groups["prefix"].Value + v + m.Groups["suffix"].Value : m.Value);
    }
    public static void Save(string path, string text)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, text, new UTF8Encoding(false, true));
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
public static class ConfigTests
{
    public static void Run()
    {
        const string original = "# comentario\r\nbst.instance.Nougat64.max_fps=\"60\"\r\notra = \"hola\"\r\n";
        var doc = new ConfigDocument(original);
        var updated = doc.Update(new Dictionary<string,string>{{"bst.instance.Nougat64.max_fps","120"}});
        if (updated != original.Replace("\"60\"", "\"120\"")) throw new Exception("Se alteró el formato.");
        try { doc.Update(new Dictionary<string,string>{{"ausente","1"}}); }
        catch (InvalidDataException)
        {
            var mixed = new ConfigDocument("a=\"1\" # nota\nb = \"2\"\n").Update(new Dictionary<string,string>{{"a","3"}});
            if (mixed != "a=\"3\" # nota\nb = \"2\"\n") throw new Exception("Se alteraron comentarios.");
            try { new ConfigDocument("a=\"1\"\na=\"2\"\n").Values(); }
            catch (InvalidDataException) { return; }
            throw new Exception("Se aceptaron claves duplicadas.");
        }
        throw new Exception("Se aceptó una clave inexistente.");
    }
}
