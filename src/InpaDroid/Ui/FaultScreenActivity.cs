using InpaDroid.Diag;

namespace InpaDroid.Ui;

/// <summary>
/// Pantalla de centralita con memoria de errores (EcuActivity, ChassisEcuActivity): leer y guardar en el historial,
/// compartir CSV o informe, borrar con copia de seguridad previa y Status continuo. Cada pantalla pone sus jobs y sus textos.
/// </summary>
public abstract class FaultScreenActivity : EcuScreenActivity
{
    /// <summary>Chasis y título de la centralita para el historial y el informe.</summary>
    protected abstract string ChassisName { get; }
    protected abstract string EcuTitle { get; }

    protected abstract string FaultReadJob { get; }
    protected abstract string FaultClearJob { get; }

    /// <summary>Encabezado de la lectura y del aviso tras el borrado.</summary>
    protected abstract string FaultsTitle { get; }

    protected abstract string ClearTitle { get; }
    protected abstract string ClearMessage(string name);
    protected abstract string ClearYes { get; }

    /// <summary>Se llama con una lectura de errores correcta, antes de guardarla.</summary>
    protected virtual void OnFaultsRead(JobResult r) { }

    /// <summary>Lectura continua de Status; cada pantalla la arranca a su manera.</summary>
    protected readonly PollRunner _poll = new();

    protected override bool PauseHeader => _busyJob || _poll.Running;
    protected override bool KeepBusyBar => _poll.Running;   // si la operación ha arrancado el Status, su barra "Parar" se queda

    protected override bool BeforeKey(int f, bool shift)
    {
        if (!base.BeforeKey(f, shift))
            return false;
        // Cualquier acción detiene la lectura continua de Status.
        StopPolling();
        return true;
    }

    protected override void OnPause()
    {
        StopPolling();
        base.OnPause();
    }

    protected void StopPolling()
    {
        if (!_poll.Stop())
            return;
        HideBusy();
        _heading.Text += " " + GetString(Resource.String.g_stopped);
    }

    protected void ConfirmClearFaults()
    {
        var name = _sgbd ?? EcuSgbd;
        JobDialogs.ConfirmJob(this, ClearTitle,
            ClearMessage(name) + "\n\n" + GetString(Resource.String.fb_clear_hint),
            name, FaultClearJob, "",
            ClearYes,
            onYes: () => Exclusive(async () =>
            {
                var sgbd = await EnsureSgbdAsync();
                if (sgbd == null)
                    return;
                // Copia de seguridad automática: la memoria de errores se lee y se guarda en el historial antes de borrarla.
                var (backup, saved) = await ReadFaultsCore(sgbd, HistoryStore.KindBackup);
                // Abortado o pantalla cerrada (atrás del sistema, Abortar justo al acabar la lectura): no se borra nada.
                if (Stopped)
                    return;
                var outcome = BackupCheck.Evaluate(backup, saved);
                if (outcome == BackupOutcome.Saved)
                {
                    await ClearFaultsCore(sgbd, outcome);
                    return;
                }
                // Sin copia solo se borra si el usuario lo confirma; el aviso dice si ha fallado la lectura o el guardado.
                var msg = outcome == BackupOutcome.NotRead ? Resource.String.fb_backup_failed_msg : Resource.String.fb_backup_save_failed_msg;
                JobDialogs.Confirm(this, GetString(Resource.String.fb_backup_failed_title)!, GetString(msg)!,
                    GetString(Resource.String.fb_clear_anyway)!,
                    () => Exclusive(() => ClearFaultsCore(sgbd, outcome)));
            }),
            extra: (GetString(Resource.String.sf_save_faults)!, SaveFaults));
    }

    async Task ClearFaultsCore(string sgbd, BackupOutcome backup)
    {
        var r = await RunJobCore(sgbd, FaultClearJob, ClearTitle, "");
        // «Borrado sin copia» solo se dice si se ha borrado; que hay copia es cierto en cualquier caso.
        if (backup != BackupOutcome.Saved && (r == null || DiagLogic.StatusError(r, "") != null))
            return;
        var status = GetString(backup switch
        {
            BackupOutcome.Saved => Resource.String.fb_backup_saved,
            BackupOutcome.NotRead => Resource.String.fb_backup_none,
            _ => Resource.String.fb_backup_not_saved,
        });
        _results.ShowInfo(FaultsTitle, status + "\n" + GetString(Resource.String.ecu_reread_faults), append: true);
    }

    // Lee la memoria de errores por la cola y, si la respuesta es correcta, la guarda en el historial. Faults es null si falla la lectura; Saved, si ha quedado guardada.
    async Task<(JobResult? Faults, bool Saved)> ReadFaultsCore(string sgbd, string kind)
    {
        var r = await RunJobCore(sgbd, FaultReadJob, FaultsTitle, "");
        if (r == null || DiagLogic.StatusError(r, "") != null)
            return (null, false);
        OnFaultsRead(r);
        return (r, HistoryStore.Save(this, ChassisName, EcuTitle, sgbd, kind, r));
    }

    // F4, «Guardar errores» e Informe: lee la memoria de errores y, si se ha leído bien, pasa la respuesta a then.
    protected void ReadFaults(Action<string, JobResult>? then = null) =>
        Exclusive(async () =>
        {
            var sgbd = await EnsureSgbdAsync();
            // Si no se puede guardar en el historial, la lectura vale igual.
            if (sgbd != null && (await ReadFaultsCore(sgbd, HistoryStore.KindRead)).Faults is { } r)
                then?.Invoke(sgbd, r);
        });

    // "Guardar errores" del aviso de borrado: lee la memoria de errores y la comparte en CSV.
    void SaveFaults() => ReadFaults((_, _) => _results.Share());

    protected void ShareReport() => ReadFaults((sgbd, r) => ReportExporter.Share(this, ChassisName, EcuTitle, sgbd, r));
}
