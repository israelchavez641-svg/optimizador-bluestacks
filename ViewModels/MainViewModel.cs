using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Optimizador.Models;
using Optimizador.Services;
namespace Optimizador.ViewModels;
public class MainViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    private string configPath = "", hardware = "", status = "Listo", instance = "", diff = "", metrics = "", log = "", cores = "4", ram = "4096";
    private int fps = 120;
    private BackupInfo? selectedBackup;
    private bool androidReady = true;
    private bool tunePower = true, watchPower = true;
    private string affinity = "0";
    public bool TunePower { get => tunePower; set { tunePower = value; Changed(); } }
    public bool WatchPower { get => watchPower; set { watchPower = value; Changed(); } }
    public string Affinity { get => affinity; set { affinity = value; Changed(); } }
    private string selectedGame = "", androidState = "Sin comprobar";
    public bool AndroidReady { get => androidReady; set { androidReady = value; Changed(); } }
    public string SelectedGame { get => selectedGame; set { selectedGame = value; Changed(); } }
    public string AndroidState { get => androidState; set { androidState = value; Changed(); } }
    public ObservableCollection<GameChoice> Games { get; } = [];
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
