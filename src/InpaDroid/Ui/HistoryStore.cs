using Android.Content;
using InpaDroid.Diag;
using Path = System.IO.Path;

namespace InpaDroid.Ui;

/// <summary>Historial de lecturas de errores: un JSON pequeño por sesión en FilesDir/history.</summary>
public static class HistoryStore
{
    public const string KindRead = SessionRecord.KindRead, KindBackup = SessionRecord.KindBackup;

    const int MaxFiles = 200;

    static string Dir(Context ctx) => Path.Combine(ctx.FilesDir?.AbsolutePath ?? "", "history");

    /// <summary>Guarda la sesión si la lectura fue correcta. Nunca lanza: devuelve false si no se ha podido escribir.</summary>
    public static bool Save(Context ctx, string chassis, string ecuTitle, string sgbd, string kind, JobResult faults)
    {
        try
        {
            if (!faults.Ok)
                return false;
            var now = DateTime.UtcNow;
            var rec = SessionRecord.FromFaults(now, chassis, ecuTitle, sgbd, kind, faults);
            // Nombre plano y saneado: la fecha ordena los archivos y el tipo evita choques en el mismo instante.
            var safeKind = new string((kind ?? "").Where(char.IsAsciiLetterOrDigit).ToArray());
            return HistoryFiles.Save(Dir(ctx), $"{now:yyyyMMddTHHmmssfff}_{safeKind}.json", rec.ToJson(), MaxFiles);
        }
        catch
        {
            // Mejor esfuerzo.
            return false;
        }
    }

    /// <summary>Todas las sesiones legibles, la más reciente primero. Los archivos corruptos se ignoran.</summary>
    public static List<SessionRecord> Load(Context ctx)
    {
        var result = new List<SessionRecord>();
        try
        {
            var dir = Dir(ctx);
            if (!Directory.Exists(dir))
                return result;
            var files = Directory.GetFiles(dir, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files.Reverse())
            {
                try
                {
                    if (SessionRecord.FromJson(File.ReadAllText(f)) is { } r)
                        result.Add(r);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return result;
    }

    public static void DeleteAll(Context ctx)
    {
        try
        {
            var dir = Dir(ctx);
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
