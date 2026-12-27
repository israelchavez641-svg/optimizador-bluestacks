# Optimizador BlueStacks

Aplicación de escritorio para Windows 10/11 x64 desarrollada con C#, .NET 8 y WPF. Permite revisar y ajustar claves existentes de BlueStacks 5, consultar métricas y restaurar copias.

## Funciones

- Detección de configuración e instancias, con selección manual de archivo.
- Diagnóstico de CPU, RAM, adaptadores gráficos, pantalla y alimentación.
- Vista previa de CPU, RAM y FPS por instancia. El modo automático propone valores según los recursos disponibles.
- Edición avanzada de claves gráficas existentes. Los valores aceptados dependen de la versión de BlueStacks.
- Preferencia de GPU de alto rendimiento y plan de energía de Windows con copia de los valores previos.
- Monitor de prioridad, CPU y memoria. En equipos NVIDIA se consultan utilización y temperatura si `nvidia-smi` está disponible.
- Watchdog opcional de prioridad alta, historial de copias y exportación de registros.
- Lista de comprobación para Free Fire y Free Fire MAX.

## Compilar y ejecutar

Instale el SDK de .NET 8 para Windows. Desde esta carpeta ejecute

```powershell
dotnet build -c Release
dotnet run -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

El ejecutable publicado queda en `publish\Optimizador.exe`.

Para ejecutar la prueba del editor de configuración

```powershell
dotnet run -c Release -- --self-test
$LASTEXITCODE
```

El código de salida 0 indica éxito. La prueba verifica la conservación del formato y el rechazo de claves inexistentes.

## Uso

1. Abra la aplicación y detecte las instancias. Si hace falta, seleccione `bluestacks.conf`.
2. Seleccione una instancia y genere la vista previa. Revise las claves y valores en Ajustes.
3. Cierre BlueStacks completamente antes de aplicar. La aplicación guarda una copia antes de escribir.
4. Para recuperar valores anteriores, seleccione una copia en Backups y logs y pulse Restaurar.
5. Active los FPS altos y los gráficos deseados dentro del juego, si están disponibles.

Las copias se guardan en la carpeta LocalAppData de la aplicación. El plan de energía activado desde el monitor se restaura al cerrar BlueStacks o la aplicación. Si la aplicación termina inesperadamente, use el historial para recuperar el plan anterior.

## Alcance y limitaciones

La aplicación no garantiza 120 FPS ni elimina límites del juego. La disponibilidad depende del hardware, el monitor, la versión de BlueStacks y el juego. No se han verificado los cambios en una sesión real de Free Fire. Solo se modifican claves presentes en el archivo. Algunas versiones pueden usar nombres distintos.

Esta versión incluye una lista de comprobación del juego. No incluye acciones ADB, limpieza de caché, control de EcoQoS, afinidad de CPU, bandeja del sistema ni diagnóstico de virtualización. El watchdog ajusta la prioridad y no restaura la prioridad del proceso mientras sigue abierto. La aplicación se ejecuta con los permisos del usuario actual y puede mostrar un error si Windows deniega la escritura.

## Estructura

- `Core/` editor de configuración y pruebas.
- `Models/` modelos de datos.
- `Services/` detección, cambios y copias.
- `ViewModels/` estado de la interfaz.
- `MainWindow.xaml` y su código asociado, interfaz y eventos.
