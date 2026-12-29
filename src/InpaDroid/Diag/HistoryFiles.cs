using System.Text;

namespace InpaDroid.Diag;

/// <summary>Escritura y purga de los JSON del historial en una carpeta.</summary>
public static class HistoryFiles
{
    /// <summary>
    /// Escribe el archivo y borra los más antiguos por nombre por encima de maxFiles. Nunca lanza:
    /// devuelve false si el archivo no ha quedado escrito entero; un fallo al purgar no cuenta.
    /// </summary>
    public static bool Save(string dir, string fileName, string content, int maxFiles)
    {
        var path = Path.Combine(dir, fileName);
        // Se escribe aparte y se renombra: una escritura a medias no llega a tener nombre de copia.
        var tmp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(dir);
            using (var file = File.Create(tmp))
            {
                file.Write(Encoding.UTF8.GetBytes(content));
                // A disco antes de renombrar: tras la copia se borra la centralita y el móvil podría apagarse.
                file.Flush(true);
            }
            File.Move(tmp, path, true);
        }
        catch
        {
            TryRun(() => File.Delete(tmp));
            return false;
        }
        TryRun(() => Prune(dir, path, maxFiles));
        return true;
    }

    // El recién escrito no se borra nunca, aunque un reloj atrasado lo deje como el más antiguo.
    static void Prune(string dir, string justWritten, int maxFiles)
    {
        var files = Directory.GetFiles(dir, "*.json");
        Array.Sort(files, StringComparer.Ordinal);
        foreach (var f in files.Where(f => f != justWritten).Take(files.Length - maxFiles))
            File.Delete(f);
    }

    static void TryRun(Action action)
    {
        try
        {
            action();
        }
        catch
        {
            // Mejor esfuerzo.
        }
    }
}
