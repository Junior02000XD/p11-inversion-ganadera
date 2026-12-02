package bo.bovium.app.data.local;

import androidx.annotation.NonNull;
import androidx.room.Entity;

/** Copia local de un proyecto en ejecución, por usuario, para elegirlo sin señal. */
@Entity(tableName = "proyectos_cache", primaryKeys = {"usuarioId", "id"})
public class ProyectoCache {

    @NonNull
    public String usuarioId = "";
    @NonNull
    public String id = "";
    public String nombre;
    public String linea;
    public String ubicacion;
    public String estado;

    public ProyectoCache() { }
}
