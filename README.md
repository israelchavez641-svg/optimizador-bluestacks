# Optimizador BlueStacks 2.0.1

Aplicación de escritorio C# y WPF para Windows 10/11 x64. Configura opciones de rendimiento existentes de BlueStacks 5 y ofrece herramientas para Free Fire y Free Fire MAX.

## Descargar

Descargue `Optimizador.exe` desde [Releases](https://github.com/israelchavez641-svg/optimizador-bluestacks/releases). También está disponible en `downloads/Optimizador.exe`. Es un ejecutable autónomo de 64 bits con .NET incluido. Windows puede solicitar confirmación al abrir un ejecutable descargado. Revise el código fuente si desea comprobar su contenido.

## Interfaz y tecnologías

La versión 2.0 incorpora navegación lateral, tarjetas, controles visuales y un icono propio. C# y WPF gestionan la aplicación de escritorio. PowerShell realiza el diagnóstico de hardware y automatiza la compilación y la generación del icono. XAML define la interfaz.

Los scripts se encuentran en `scripts/` y los recursos gráficos en `Assets/`.

## Uso

1. Abra la aplicación y seleccione la instancia detectada. Si no aparece, seleccione el archivo `bluestacks.conf` desde Inicio.
2. Pulse **Optimizar todo** para generar una propuesta de CPU, RAM, FPS y resolución. Revise la vista previa en Ajustes.
3. Use **Cerrar BlueStacks** antes de aplicar. Si el cierre normal falla, la aplicación ofrece un cierre forzado con confirmación. Detener el servicio o escribir la configuración puede requerir ejecutar la aplicación como administrador.
4. Pulse **Aplicar cambios**. Se guarda una copia previa. En Backups y logs puede restaurarla.
5. En Monitor puede activar el watchdog, ajustar la preferencia de GPU y elegir un plan de energía. El watchdog restaura prioridad, afinidad y ahorro de energía al desactivarse o al cerrar el reproductor. El plan activado se restaura al cerrar BlueStacks o la aplicación.
6. En Free Fire, seleccione la instancia. La aplicación busca accesos directos de BlueStacks en el escritorio y el menú Inicio. Elija Free Fire o Free Fire MAX y pulse **Abrir juego**. La apertura usa el reproductor de BlueStacks y la instancia seleccionada. Si no hay acceso directo, puede seleccionar manualmente un juego instalado.
7. Las acciones adicionales de Android requieren una conexión ADB previamente disponible. La limpieza de caché puede afectar otras aplicaciones. Las animaciones originales se guardan antes de modificarse.
7. Active gráficos Ultra o Máximo y FPS altos dentro del juego cuando estén disponibles.

Las copias se guardan en `%LOCALAPPDATA%\OptimizadorBlueStacks`. Los temporales antiguos se archivan sin borrar datos de usuario. La restauración de temporales recupera la copia más reciente sin sobrescribir archivos existentes.

## Compilar

Instale el SDK de .NET 8 para Windows. Desde la carpeta del proyecto ejecute

```powershell
dotnet build -c Release
dotnet run -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o publish
```

También puede ejecutar `& .\scripts\Build.ps1`. Para regenerar el icono ejecute `& .\scripts\Build-Brand.ps1` antes de compilar.

Prueba del editor de configuración

```powershell
$p = Start-Process .\bin\Release\net8.0-windows\Optimizador.exe -ArgumentList '--self-test' -Wait -PassThru
$p.ExitCode
```

Un código 0 indica éxito.

## Alcance

Los 120 FPS dependen del hardware, la versión de BlueStacks y las opciones que ofrezca el juego. La aplicación no garantiza 120 FPS ni modifica archivos internos del juego. Solo cambia claves presentes en la configuración. Los valores gráficos avanzados dependen de la versión y se introducen manualmente. No habilita acceso ADB ni modifica protecciones de Windows. La temperatura de GPU se muestra cuando `nvidia-smi` está disponible. No se ha validado en una sesión real de Free Fire en este entorno.

La aplicación se ejecuta con los permisos del usuario actual. Si Windows deniega una operación, se registra el error. El cierre inesperado de la aplicación puede impedir la restauración automática del plan de energía. En ese caso restaure la copia desde el historial.

## Estructura

- `Core/` editor y prueba de configuración.
- `Models/` modelos.
- `Services/` detección, ajustes, Android y copias.
- `ViewModels/` estado de la interfaz.
- `MainWindow.xaml` e interfaz asociada.
