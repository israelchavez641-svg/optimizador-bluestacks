param([string] $Output = (Join-Path (Split-Path -Parent $PSScriptRoot) 'publish'))
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!(Test-Path (Join-Path $root 'Assets\brand.ico'))) { & (Join-Path $PSScriptRoot 'Build-Brand.ps1') }
& dotnet publish (Join-Path $root 'Optimizador.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o $Output
if ($LASTEXITCODE -ne 0) { throw 'La compilación falló.' }
Write-Output (Join-Path $Output 'Optimizador.exe')
