namespace Optimizador.Models;
public record DeviceInfo(string Cpu, int Threads, long RamMb, string Gpus, string Display, string Power);
public record InstanceInfo(string Name, Dictionary<string,string> Settings);
public record BackupInfo(string Directory, string ConfigPath, DateTime Created, string? PowerScheme, string? GpuPath, string? GpuValue);
public record Difference(string Key, string Current, string Next);
