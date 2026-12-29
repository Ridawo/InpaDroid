namespace InpaDroid.Diag;

// Jobs que solo leen: se pueden reenviar solos tras reconectar, repetir en bucle (status) y ejecutar sin confirmar.
// Todo lo demás (borrados, activaciones, codificación) lo decide el usuario.
public static class JobPolicy
{
    static readonly string[] ReadOnlyPrefixes = ["STATUS_", "IDENT", "FS_LESEN", "INFO", "SERIENNUMMER", "HS_LESEN", "IS_LESEN"];

    // Aunque empiecen por un prefijo de lectura, escriben o activan (p. ej. STATUS_VORGEBEN enciende luces desde el módulo de luces).
    static readonly string[] WriteMarkers = ["VORGEBEN", "SCHREIBEN", "LOESCHEN", "STEUERN", "SETZEN", "RESET", "ABGLEICH", "PROGRAMMIEREN", "SPEICHERN", "AKTIVIEREN", "UEBERNEHMEN", "FREISCHALTEN", "ANLERN", "SPERR"];

    // Tienen nombre de lectura, pero el telegrama que mandan escribe, activa o cambia de sesión (comprobado en los .prg).
    // Van por nombre exacto: no hay una palabra común que los distinga de las lecturas de verdad.
    static readonly HashSet<string> ActingJobs = new(StringComparer.OrdinalIgnoreCase)
    {
        // Mandan el telegrama de una activación: NGAG del módulo general, bomba de combustible, control de crucero y lámparas.
        "STATUS_INRS", "STATUS_SOLL_IST", "STATUS_FGRMOT_PLUS", "STATUS_FGRMOT_MINUS",
        "STATUS_FGRPOT_PLUS", "STATUS_KU_PLUS", "STATUS_SPANNUNG", "STATUS_INKREMENTE", "STATUS_SENSE_LESEN", "STATUS_ZUSATZ_BLINKER",
        // Escriben datos en la centralita o cambian su modo de test.
        "STATUS_WRITE_AUX_NORM", "STATUS_SENSORPARAMETER", "STATUS_ROC", "STATUS_ECU_CONNECTIONS", "STATUS_SELBSTTEST_SCHRITTMOTORE",
        // Lanzan rutinas o autotests; la tabla de funciones de STATUS_CFL incluye ECU_RESET y CLEAR_EEPROM.
        "STATUS_ECU_SELBSTTEST", "STATUS_PGS_ANTENNEN_TEST", "STATUS_TOGGLE_TASTER", "STATUS_FNDCOM_FUNKTION", "STATUS_CFL",
        // Cambian de sesión de diagnosis, piden acceso de seguridad o cargan un bloque binario antes de leer.
        "STATUS_CALIB", "IDENT_OLD", "STATUS_LL_DREHZAHL_770", "FS_LESEN_KB90", "FS_LESEN_EEPROM", "STATUS_DREHRATE_EMPFINDLICHKEIT",
    };

    public static bool HasWriteMarker(string job)
    {
        foreach (var w in WriteMarkers)
            if (job.Contains(w, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    public static bool IsReadOnly(string job)
    {
        job = job.Trim();
        if (HasWriteMarker(job) || ActingJobs.Contains(job))
            return false;
        foreach (var p in ReadOnlyPrefixes)
            if (job.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                return true;
        // Lecturas de codificación / orden de vehículo (C_FA_LESEN, CODIERDATEN_LESEN...): solo leen.
        return CodingBackup.IsCodingReadJob(job);
    }
}
