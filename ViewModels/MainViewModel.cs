using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Optimizador.Models;
namespace Optimizador.ViewModels;
public class MainViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    private string configPath = "", hardware = "", status = "Listo", instance = "", diff = "", metrics = "", log = "", cores = "4", ram = "4096";
    private int fps = 120;
    private BackupInfo? selectedBackup;
    private string advancedKey = "", advancedValue = "";
    public string AdvancedKey { get => advancedKey; set { advancedKey = value; Changed(); } }
    public string AdvancedValue { get => advancedValue; set { advancedValue = value; Changed(); } }
    public ObservableCollection<string> AdvancedKeys { get; } = [];
    public string ConfigPath { get => configPath; set { configPath = value; Changed(); } }
    public string Hardware { get => hardware; set { hardware = value; Changed(); } }
    public string Status { get => status; set { status = value; Changed(); } }
    public string Instance { get => instance; set { instance = value; Changed(); } }
    public string Cores { get => cores; set { cores = value; Changed(); } }
    public string Ram { get => ram; set { ram = value; Changed(); } }
    public int Fps { get => fps; set { fps = value; Changed(); } }
    public string Diff { get => diff; set { diff = value; Changed(); } }
    public string Metrics { get => metrics; set { metrics = value; Changed(); } }
    public string Log { get => log; set { log = value; Changed(); } }
    public BackupInfo? SelectedBackup { get => selectedBackup; set { selectedBackup = value; Changed(); } }
    public ObservableCollection<string> Instances { get; } = [];
    public ObservableCollection<BackupInfo> Backups { get; } = [];
    public int[] FpsOptions { get; } = [60, 90, 120, 240];
    public void Record(string message)
    {
        Status = message;
        Log += $"[{DateTime.Now:HH:mm:ss}] {message}\n";
    }
}
