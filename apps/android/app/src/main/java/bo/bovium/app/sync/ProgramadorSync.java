package bo.bovium.app.sync;

import android.content.Context;

import androidx.work.BackoffPolicy;
import androidx.work.Constraints;
import androidx.work.ExistingWorkPolicy;
import androidx.work.NetworkType;
import androidx.work.OneTimeWorkRequest;
import androidx.work.WorkManager;

import java.util.concurrent.TimeUnit;

/** Encola el envío de avances en WorkManager, solo con red disponible. */
public class ProgramadorSync implements ProgramadorEnvio {

    private static final String NOMBRE_TRABAJO = "subir-avances";

    private final Context contexto;

    public ProgramadorSync(Context contexto) {
        this.contexto = contexto.getApplicationContext();
    }

    @Override
    public void programar() {
        Constraints restricciones = new Constraints.Builder()
                .setRequiredNetworkType(NetworkType.CONNECTED)
                .build();
        OneTimeWorkRequest pedido = new OneTimeWorkRequest.Builder(SubirAvancesWorker.class)
                .setConstraints(restricciones)
                .setBackoffCriteria(BackoffPolicy.EXPONENTIAL, 30, TimeUnit.SECONDS)
                .build();
        // APPEND_OR_REPLACE: un avance encolado mientras corre un envío también se manda.
        WorkManager.getInstance(contexto)
                .enqueueUniqueWork(NOMBRE_TRABAJO, ExistingWorkPolicy.APPEND_OR_REPLACE, pedido);
    }
}
