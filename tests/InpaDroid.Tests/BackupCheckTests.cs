using InpaDroid.Diag;

namespace InpaDroid.Tests;

public sealed class BackupCheckTests
{
    static JobResult Read(params (string Key, string Value)[] set) =>
        new() { Ok = true, JobStatus = "OKAY", Sets = [set.ToDictionary(v => v.Key, v => v.Value)] };

    [Fact]
    public void Evaluate_WrittenFaultsAreSaved() =>
        Assert.Equal(BackupOutcome.Saved, BackupCheck.Evaluate(Read(("F_ORT_NR", "12"), ("F_ORT_TEXT", "Sensor")), true));

    [Fact]
    public void Evaluate_FailedReadIsNotRead() =>
        Assert.Equal(BackupOutcome.NotRead, BackupCheck.Evaluate(null, false));

    [Fact]
    public void Evaluate_ReadButNotWrittenIsNotSaved() =>
        Assert.Equal(BackupOutcome.NotSaved, BackupCheck.Evaluate(Read(("F_ORT_NR", "12")), false));

    // Memoria sin fallos: la copia vacía es correcta y no hay que preguntar otra vez.
    [Theory]
    [InlineData("JOB_STATUS", "OKAY")]
    [InlineData("F_VERSION", "2")]
    [InlineData("F_ANZ_NR", "0")]
    [InlineData("F_CODEHEX", "")]
    public void Evaluate_EmptyFaultMemoryIsSaved(string key, string value) =>
        Assert.Equal(BackupOutcome.Saved, BackupCheck.Evaluate(Read((key, value)), true));

    // Fallos sin F_ORT_NR: el historial no los recoge aunque el archivo se haya escrito.
    [Theory]
    [InlineData("F_CODEHEX", "1A 2B")]
    [InlineData("F_ANZ_NR", "3")]
    [InlineData("F_CODE", "17")]
    [InlineData("f_text", "Sensor")]
    public void Evaluate_FaultsTheHistoryCannotRecordAreNotSaved(string key, string value) =>
        Assert.Equal(BackupOutcome.NotSaved, BackupCheck.Evaluate(Read((key, value)), true));
}
