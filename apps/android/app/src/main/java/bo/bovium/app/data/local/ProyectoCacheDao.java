package bo.bovium.app.data.local;

import androidx.room.Dao;
import androidx.room.Insert;
import androidx.room.OnConflictStrategy;
import androidx.room.Query;
import androidx.room.Transaction;

import java.util.List;

/** Acceso a la copia local de los proyectos en ejecución. */
@Dao
public interface ProyectoCacheDao {

    @Query("SELECT * FROM proyectos_cache WHERE usuarioId = :usuarioId")
    List<ProyectoCache> deUsuario(String usuarioId);

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    void guardarTodos(List<ProyectoCache> proyectos);

    @Query("DELETE FROM proyectos_cache WHERE usuarioId = :usuarioId")
    void borrarDeUsuario(String usuarioId);

    /** Reemplaza toda la copia del usuario por la lista nueva, en una sola transacción. */
    @Transaction
    default void reemplazar(String usuarioId, List<ProyectoCache> nuevos) {
        borrarDeUsuario(usuarioId);
        guardarTodos(nuevos);
    }
}
