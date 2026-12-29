namespace InpaDroid.Diag;

/// <summary>Resultado de la copia previa al borrado; solo Saved permite borrar sin volver a preguntar.</summary>
public enum BackupOutcome { Saved, NotRead, NotSaved }

/// <summary>Decide si la copia de la memoria de errores sirve para borrar.</summary>
public static class BackupCheck
{
    /// <param name="faults">Lectura correcta, o null si ha fallado.</param>
    /// <param name="written">El archivo del historial ha quedado escrito.</param>
    public static BackupOutcome Evaluate(JobResult? faults, bool written)
    {
        if (faults == null)
            return BackupOutcome.NotRead;
        return written && !HasUnrecordedFaults(faults) ? BackupOutcome.Saved : BackupOutcome.NotSaved;
    }

    // Algunas SGBD (10DDE30, jbit...) dan los fallos sin F_ORT_NR y el historial no los recoge: esa copia saldría vacía.
    static bool HasUnrecordedFaults(JobResult r) =>
        !r.Sets.Any(FaultInfo.IsFault) && r.Sets.Any(set => set.Any(v => IsFaultValue(v.Key, v.Value.Trim())));

    static bool IsFaultValue(string key, string value) => key.ToUpperInvariant() switch
    {
        "F_CODE" or "F_CODEHEX" or "F_TEXT" => value.Length > 0,
        "F_ANZ_NR" => value.Length > 0 && value != "0",
        _ => false,
    };
}
