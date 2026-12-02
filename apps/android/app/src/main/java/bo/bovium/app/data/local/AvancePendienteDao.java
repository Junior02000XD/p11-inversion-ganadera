package bo.bovium.app.data.local;

import androidx.lifecycle.LiveData;
import androidx.room.Dao;
import androidx.room.Insert;
import androidx.room.OnConflictStrategy;
import androidx.room.Query;

import java.util.List;

/** Acceso a la cola de avances en el celular. */
@Dao
public interface AvancePendienteDao {

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    void guardar(AvancePendiente avance);

    /** Los pendientes de envío del usuario, del más viejo al más nuevo. */
    @Query("SELECT * FROM avances_pendientes WHERE usuarioId = :usuarioId AND estado = 'Pendiente' ORDER BY creadoEn ASC")
    List<AvancePendiente> pendientes(String usuarioId);

    /** Todos los avances del usuario, del más nuevo al más viejo. */
    @Query("SELECT * FROM avances_pendientes WHERE usuarioId = :usuarioId ORDER BY creadoEn DESC")
    LiveData<List<AvancePendiente>> observarTodos(String usuarioId);

    @Query("SELECT * FROM avances_pendientes WHERE id = :id")
    AvancePendiente buscar(String id);

    @Query("DELETE FROM avances_pendientes WHERE id = :id")
    void borrar(String id);
}
