package bo.bovium.app.data.local;

import android.content.Context;

import androidx.room.Database;
import androidx.room.Room;
import androidx.room.RoomDatabase;

/** Base de datos local de la app: cola de avances y copia de proyectos. */
@Database(entities = {AvancePendiente.class, ProyectoCache.class}, version = 1, exportSchema = false)
public abstract class BaseLocal extends RoomDatabase {

    private static volatile BaseLocal instancia;

    /** Devuelve la única instancia de la base (se crea la primera vez). */
    public static BaseLocal obtener(Context contexto) {
        if (instancia == null) {
            synchronized (BaseLocal.class) {
                if (instancia == null) {
                    instancia = Room.databaseBuilder(
                            contexto.getApplicationContext(), BaseLocal.class, "bovium.db").build();
                }
            }
        }
        return instancia;
    }

    public abstract AvancePendienteDao avancesDao();

    public abstract ProyectoCacheDao proyectosDao();
}
