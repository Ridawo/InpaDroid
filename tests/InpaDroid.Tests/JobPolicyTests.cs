using InpaDroid.Diag;

namespace InpaDroid.Tests;

public sealed class JobPolicyWriteGuardTests
{
    // Empiezan por un prefijo de lectura pero escriben o activan: deben pedir confirmación y no reenviarse solos.
    [Theory]
    [InlineData("STATUS_VORGEBEN")]
    [InlineData("STATUS_ZAEHLER_RUECKSETZEN")]
    [InlineData("STATUS_ADAPTION_RESET")]
    [InlineData("INFO_SPEICHERN")]
    [InlineData("STATUS_ANLERNEN")]
    [InlineData("STATUS_SPERRE")]
    [InlineData("CODIERDATEN_LESEN_UEBERNEHMEN")]
    [InlineData("STATUS_FUNKTION_AKTIVIEREN")]
    [InlineData("status_vorgeben")]
    [InlineData("IDENT_SCHREIBEN")]
    [InlineData("SERIENNUMMER_SCHREIBEN")]
    [InlineData("INFO_LOESCHEN")]
    [InlineData("FS_LESEN_UND_LOESCHEN")]
    [InlineData("STATUS_STEUERN_TEST")]
    public void ReadPrefixWithWriteMarker_IsNotReadOnly(string job) => Assert.False(JobPolicy.IsReadOnly(job));

    [Theory]
    [InlineData("STATUS_STEUERGERAET")]   // "STEUER" sin la N de STEUERN sigue siendo lectura
    [InlineData("STATUS_IO_LESEN")]
    [InlineData("STATUS_DIGITAL_GM3_EA")]
    public void ReadJobs_StayReadOnly(string job) => Assert.True(JobPolicy.IsReadOnly(job));
}

public sealed class JobPolicyActingStatusTests
{
    // Jobs reales con nombre de lectura que mandan un telegrama de escritura o activación (entre paréntesis, una SGBD que lo tiene).
    [Theory]
    [InlineData("STATUS_INRS")]                      // conecta la salida NGAG antes de leer (ZKE3_GM5)
    [InlineData("STATUS_SOLL_IST")]                  // fija el caudal de la bomba de combustible (EKP_DS2)
    [InlineData("STATUS_FGRMOT_PLUS")]               // conmuta la etapa del motor del control de crucero (FGR2)
    [InlineData("STATUS_FGRMOT_MINUS")]
    [InlineData("STATUS_SENSE_LESEN")]               // enciende y apaga la lámpara elegida (LM_60, FRM_70)
    [InlineData("STATUS_ZUSATZ_BLINKER")]            // enciende los intermitentes adicionales (LM_60)
    [InlineData("STATUS_WRITE_AUX_NORM")]            // $3B: escribe la norma de vídeo (VID_E65)
    [InlineData("STATUS_SENSORPARAMETER")]           // $3B (FLA_65)
    [InlineData("STATUS_ROC")]                       // $2E: login y fin de diagnosis del ROC del airbag (ACSM2)
    [InlineData("STATUS_ECU_CONNECTIONS")]           // $2E: prueba de eCall, antenas y altavoz (TELE60_3)
    [InlineData("STATUS_SELBSTTEST_SCHRITTMOTORE")]  // apaga el bit de test de diagnosis (IHKA60)
    [InlineData("STATUS_ECU_SELBSTTEST")]            // $31: lanza el autotest (PGS_E65)
    [InlineData("STATUS_PGS_ANTENNEN_TEST")]         // $31: lanza la prueba de antenas (PGS_E65)
    [InlineData("STATUS_FNDCOM_FUNKTION")]           // $31: la rutina de STEUERN_FNDCOM_ANLERNEN (CAS)
    [InlineData("STATUS_CFL")]                       // $31: su tabla de funciones incluye ECU_RESET y CLEAR_EEPROM (TMBHE65)
    [InlineData("STATUS_CALIB")]                     // $10: cambia de sesión de diagnosis (DSC_56)
    [InlineData("IDENT_OLD")]                        // $10 y $27: sesión y acceso de seguridad (EMS2K)
    [InlineData("FS_LESEN_EEPROM")]                  // carga un bloque binario en el SG antes de leer (DSC57)
    [InlineData("STATUS_DREHRATE_EMPFINDLICHKEIT")]
    [InlineData("STATUS_FGRPOT_PLUS")]               // comando 07, el de STEUERN_KUPPLUNG_AKTIV (FGR2)
    [InlineData("STATUS_KU_PLUS")]
    [InlineData("STATUS_SPANNUNG")]
    [InlineData("STATUS_INKREMENTE")]
    [InlineData("STATUS_TOGGLE_TASTER")]             // $31: lanza la prueba de los pulsadores (PGS_56)
    [InlineData("STATUS_LL_DREHZAHL_770")]           // el telegrama de LOGIN_REQUEST (DDE22DS0)
    [InlineData("FS_LESEN_KB90")]                    // el telegrama de LOGIN_DSC (DSC_E46)
    [InlineData(" status_inrs ")]
    public void ReadNamedJobsThatAct_AreNotReadOnly(string job) => Assert.False(JobPolicy.IsReadOnly(job));

    // Nombres reales parecidos a los anteriores, o que suenan a escritura, pero que solo mandan telegramas de lectura.
    [Theory]
    [InlineData("STATUS_CFL_150N")]
    [InlineData("STATUS_FNDCOM")]
    [InlineData("STATUS_SELBSTTEST")]
    [InlineData("STATUS_GAIN_LESEN")]
    [InlineData("STATUS_AUTOINIT")]
    [InlineData("STATUS_CALIBRATION")]
    [InlineData("STATUS_MAKESNAPSHOTEEPROM1")]
    [InlineData("STATUS_LAMPENAUSGANG_ENTPRELLT_LESEN")]
    [InlineData("STATUS_MESSWERTBLOCK_LESEN")]
    [InlineData("STATUS_EEPROM")]
    [InlineData("STATUS_MOTOR_KLAPPENPOSITION")]
    [InlineData("FS_LESEN_DETAIL")]
    [InlineData("IDENT_AIF")]
    [InlineData("SERIENNUMMER_LESEN")]
    [InlineData("IS_LESEN_DETAIL")]
    [InlineData("HS_LESEN")]
    [InlineData("C_C_LESEN")]
    public void SimilarRealReads_StayReadOnly(string job) => Assert.True(JobPolicy.IsReadOnly(job));
}

public sealed class JobPolicyCodingReadTests
{
    // Lecturas de codificación / orden de vehículo: sin confirmación de escritura.
    [Theory]
    [InlineData("C_FA_LESEN")]
    [InlineData("C_FG_LESEN")]
    [InlineData("CODIERDATEN_LESEN")]
    [InlineData("aif_lesen")]
    [InlineData("ZIF_LESEN")]
    public void CodingReads_AreReadOnly(string job) => Assert.True(JobPolicy.IsReadOnly(job));

    // La marca de escritura sigue mandando aunque el nombre parezca de lectura de codificación.
    [Theory]
    [InlineData("C_FA_SCHREIBEN")]
    [InlineData("CODIERDATEN_LESEN_UND_SCHREIBEN")]
    [InlineData("C_FA_LESEN_RESET")]
    [InlineData("FA_LESEN_SPEICHERN")]
    [InlineData("CODIERUNG_LESEN_STEUERN")]
    public void CodingNamesWithWriteMarker_AreNotReadOnly(string job) => Assert.False(JobPolicy.IsReadOnly(job));
}
