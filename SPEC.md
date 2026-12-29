# InpaDroid — especificación común

> Documento de diseño inicial, puesto al día con el código. Las normas para contribuir, el formato de los
> catálogos y las pruebas están en [CONTRIBUTING.md](CONTRIBUTING.md); si algo no coincide, manda el código.

App Android (C#, .NET 10, `net10.0-android36.1`) que imita a BMW INPA usando **ediabaslib** (GPLv3,
https://github.com/uholeschak/ediabaslib) como motor EDIABAS. No incluye ningún archivo de BMW:
el usuario copia sus `.prg`/`.grp` a una carpeta del móvil.

## Rutas
- Proyecto: la raíz de este repositorio
- App: `src/InpaDroid/InpaDroid.csproj` (namespace raíz `InpaDroid`)
- ediabaslib: `external/ediabaslib/` (ya copiado, sin `.git`)
- Datos BMW de referencia (NO van dentro de la APK, están en `.gitignore`):
  `datos_bmw/st212/` = lo extraído de `St212.exe` (Standard Tools 2.12): `Ecu/` (32 `.prg` base),
  `Bin/` (`EDIABAS.ini`), `INPA/CFGDAT` y `INPA/SGDAT` (cabeceras y script de inicio `startus.ips`).
- Entorno: `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH`, JDK en
  `/usr/lib/jvm/java-21-openjdk-amd64`, Android SDK en `$HOME/Android/Sdk`.

## Contrato de la capa de diagnóstico (`InpaDroid.Diag`)
```csharp
namespace InpaDroid.Diag;

public enum AdapterType { UsbKDcan, Enet, Elm327Bluetooth, Elm327Wifi }

public sealed class AdapterSettings
{
    public AdapterType Type { get; set; } = AdapterType.UsbKDcan;
    public string BluetoothAddress { get; set; } = "";        // MAC del ELM327
    public string EnetHost { get; set; } = "auto";            // "auto", IP o nombre de host
    public string ElmWifiHost { get; set; } = "192.168.0.10:35000";
    public string EcuPath { get; set; } = "";                 // carpeta con .prg/.grp
    public static AdapterSettings Load(Android.Content.Context ctx);   // SharedPreferences
    public void Save(Android.Content.Context ctx);
}

public sealed class EcuFile                    // un .prg o .grp de la carpeta
{
    public string Name { get; init; } = "";    // sin extensión, p.ej. "D_MOTOR"
    public string FullPath { get; init; } = "";
    public bool IsGroup { get; init; }         // true para .grp
}

public sealed class JobInfo
{
    public string Name { get; init; } = "";
    public string Comment { get; init; } = "";
    public IReadOnlyList<string> Arguments { get; init; } = [];   // nombres de argumentos
    public IReadOnlyList<string> Results { get; init; } = [];
}

public sealed class JobResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = "";
    // Un diccionario por set de resultados (sin el set 0 de sistema). Valor ya formateado como texto.
    public IReadOnlyList<IReadOnlyDictionary<string, string>> Sets { get; init; } = [];
    public string JobStatus { get; init; } = "";   // JOB_STATUS del último set si existe
}

public sealed class DiagService : IDisposable
{
    public DiagService(Android.Content.Context context, AdapterSettings settings);
    public IReadOnlyList<EcuFile> ScanEcuFolder();            // ordena .grp primero, luego .prg, alfabético
    // Las tareas se ejecutan en un hilo de fondo y se serializan (EdiabasNet no es thread-safe).
    public Task<JobResult> RunJobAsync(string sgbd, string job, string args = "", string results = "");
    public Task<IReadOnlyList<JobInfo>> GetJobsAsync(string sgbd);   // offline, desde el .prg (_JOBS etc.)
    public Task<string> ResolveVariantAsync(string sgbd);           // .grp -> nombre del .prg real
    public Task<(double? Ubatt, bool? Ignition, string? Error)> ReadBatteryIgnitionAsync(); // UTILITY STATUS_UBATT / STATUS_ZUENDUNG
    public void Abort();
    public void Dispose();
}
```
Notas: el adaptador USB es FTDI (puerto `"FTDI0"`), ENET usa `EdInterfaceEnet`, ELM327 BT usa el puerto
`"BLUETOOTH:<MAC>;ELM327"` y ELM327 WiFi usa `"ELM327WIFI:<host>"`. El bloque de arriba es un resumen de la
API, no la lista completa de miembros.

## UI (`InpaDroid.Ui`)
Aspecto móvil con azul BMW (#1C69D4) y tema claro u oscuro. Las opciones de cada pantalla son tarjetas
táctiles; las de Shift (destructivas) van en rojo y al final, y "Volver" (F10) es la flecha de la cabecera.
Un teclado físico puede usar F1–F10, Shift y Escape. La cabecera muestra **Batería** y **Encendido**,
que se refrescan cada ~2 s y se pausan mientras hay un job o un status en marcha.

Pantallas principales:
1. **MainActivity**: tarjetas para identificar el vehículo, elegir centralita, abrir un chasis (E39, E46,
   E60, E90, F30, F10), historial, ajustes, información y salir. Si falta el adaptador o los archivos ECU
   añade la tarjeta "Empezar" (`ConnectionCheckActivity`).
2. **EcuSelectActivity**: lista de `EcuFile` con buscador; grupos (`.grp`) arriba con distintivo.
3. **EcuActivity**: F1 Info, F2 Ident, F3 informe para el cliente, F4 memoria de errores, Shift+F4 borrar
   (con confirmación), F5 Status, F6 Steuern, F7 todos los jobs (argumentos separados por `;`), F8 datos de
   codificación (nunca escribe), F9 copiar, F10 volver. En los errores se destacan `F_ORT_NR` y `F_ORT_TEXT`.
4. **SettingsActivity**: tipo de adaptador, dispositivo Bluetooth emparejado, host ENET, host ELM WiFi,
   carpeta ECU (por defecto `<almacenamiento externo de la app>/Ecu`) e importación de archivos.

Lo que escribe o activa algo pide confirmación (`JobDialogs.ConfirmJob`; `JobPolicy` decide qué jobs son de
solo lectura). Los errores se muestran en pantalla sin cerrar la app.

## Menús por chasis
Cada chasis es un catálogo JSON, `src/InpaDroid/Ui/Chassis/<id>_catalog.json` (con su versión
`.en.json`), y los tipos están en `Ui/Chassis/ChassisModel.cs`. El formato se describe en
[CONTRIBUTING.md](CONTRIBUTING.md#formato-del-catálogo) y el estado de las pruebas en coche en
[docs/verified-ecus.md](docs/verified-ecus.md).

El E39 va por línea K (DS2/KWP2000): solo sirve el cable K+DCAN USB (FTDI) con el puente de los pines 7/8.
Sus datos de referencia se guardan en `datos_bmw/e39/` (en `.gitignore`; nunca dentro de la APK).
