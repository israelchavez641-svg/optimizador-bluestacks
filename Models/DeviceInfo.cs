namespace Optimizador.Models;
public record DeviceInfo(string Cpu, int Cores, int Threads, long RamMb, string Gpus, string Display, string Power, string Virtualization);
public record InstanceInfo(string Name, Dictionary<string,string> Settings);
public record BackupInfo(string Directory, string ConfigPath, DateTime Created, string? PowerScheme, string? GpuPath, string? GpuValue);
public record Difference(string Key, string Current, string Next);
