package bo.bovium.app.sync;

import android.content.Context;

import androidx.annotation.NonNull;
import androidx.work.Worker;
import androidx.work.WorkerParameters;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.data.repository.AvancesRepositorio;

/** Envía los avances pendientes en segundo plano. Sin conexión reintenta; con 401 espera a un nuevo login. */
public class SubirAvancesWorker extends Worker {

    public SubirAvancesWorker(@NonNull Context contexto, @NonNull WorkerParameters parametros) {
        super(contexto, parametros);
    }

    @NonNull
    @Override
    public Result doWork() {
        AvancesRepositorio repo = BoviumApp.de(getApplicationContext()).avances();
        AvancesRepositorio.ResumenEnvio resumen = repo.enviarPendientes();
        return resumen.sinConexion ? Result.retry() : Result.success();
    }
}
