using InpaDroid.Diag;

namespace InpaDroid.Tests;

public sealed class HistoryFilesTests : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("inpadroid-history-").FullName;
    string Dir => Path.Combine(_root, "history");

    public void Dispose() => Directory.Delete(_root, true);

    string[] Names() => Directory.GetFileSystemEntries(Dir).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void Save_CreatesDirectoryAndWritesOnlyTheRecord()
    {
        Assert.True(HistoryFiles.Save(Dir, "1_backup.json", "{\"a\":\"ñ\"}", 10));

        Assert.Equal(["1_backup.json"], Names());
        Assert.Equal("{\"a\":\"ñ\"}", File.ReadAllText(Path.Combine(Dir, "1_backup.json")));
    }

    [Fact]
    public void Save_UnwritableDestinationReturnsFalse()
    {
        // Un archivo ocupa el sitio de la carpeta: falla en cualquier sistema y también como root.
        File.WriteAllText(Dir, "");

        Assert.False(HistoryFiles.Save(Dir, "1_backup.json", "{}", 10));
    }

    [Fact]
    public void Save_FailureAfterWritingContentLeavesNothingBehindAndKeepsOldRecords()
    {
        // Una carpeta con el nombre final: el contenido se escribe, pero no puede pasar a su nombre definitivo.
        Directory.CreateDirectory(Path.Combine(Dir, "2_backup.json"));
        File.WriteAllText(Path.Combine(Dir, "1_read.json"), "{}");

        Assert.False(HistoryFiles.Save(Dir, "2_backup.json", "{}", 1));

        Assert.Equal(["1_read.json", "2_backup.json"], Names());
    }

    [Fact]
    public void Save_PruneFailureStillCountsAsSaved()
    {
        // Sin permiso de lectura, la carpeta admite archivos nuevos pero no se puede listar. No vale en Windows ni como root.
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
            return;
        Directory.CreateDirectory(Dir);
        File.SetUnixFileMode(Dir, UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => Directory.GetFiles(Dir));
            Assert.True(HistoryFiles.Save(Dir, "1_backup.json", "{}", 1));
        }
        finally
        {
            File.SetUnixFileMode(Dir, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        Assert.Equal(["1_backup.json"], Names());
    }

    [Fact]
    public void Save_KeepsOnlyTheNewestRecords()
    {
        for (int i = 1; i <= 5; i++)
            Assert.True(HistoryFiles.Save(Dir, $"{i}_read.json", "{}", 3));

        Assert.Equal(["3_read.json", "4_read.json", "5_read.json"], Names());
    }

    [Fact]
    public void Save_NeverPrunesTheRecordJustWritten()
    {
        // Reloj del móvil atrasado: el archivo nuevo queda como el más antiguo por nombre.
        foreach (var n in new[] { "7", "8", "9" })
            Assert.True(HistoryFiles.Save(Dir, n + "_read.json", "{}", 3));

        Assert.True(HistoryFiles.Save(Dir, "1_backup.json", "{}", 3));

        Assert.Equal(["1_backup.json", "8_read.json", "9_read.json"], Names());
    }
}
