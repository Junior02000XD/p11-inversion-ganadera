package bo.bovium.app.sync;

/** Pide que la cola de avances se envíe en cuanto haya red. Lo implementa WorkManager. */
public interface ProgramadorEnvio {
    void programar();
}
