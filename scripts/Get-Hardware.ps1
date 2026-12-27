$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$processors = @(Get-CimInstance -ClassName Win32_Processor)
$graphics = @(Get-CimInstance -ClassName Win32_VideoController)
$result = [ordered]@{
    Cpu = ($processors.Name -join ' / ')
    Cores = [int](($processors | Measure-Object NumberOfCores -Sum).Sum)
    Gpus = ($graphics.Name -join ' / ')
    Virtualization = if ($processors.VirtualizationFirmwareEnabled -contains $true) { 'Activa' }
        elseif ($processors.VirtualizationFirmwareEnabled -contains $false) { 'No disponible en firmware' }
        else { 'No disponible' }
}
$result | ConvertTo-Json -Compress
