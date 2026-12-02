package bo.bovium.app.ui.productor;

import android.app.Application;
import android.graphics.Bitmap;
import android.net.Uri;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.MutableLiveData;

import java.io.File;
import java.io.IOException;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.OffsetDateTime;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.temporal.ChronoUnit;
import java.util.UUID;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.R;
import bo.bovium.app.core.Fotos;
import bo.bovium.app.di.Contenedor;
import bo.bovium.app.modelo.NuevoAvance;

/** Estado del formulario de avance. Vive en el ViewModel para que un giro de pantalla no lo borre. */
public class RegistrarAvanceViewModel extends AndroidViewModel {

    private static final int LADO_MINIATURA = 480;

    /** Foto lista para enviar: ya achicada, con su miniatura. */
    public static final class Foto {
        public final File archivo;
        public final Bitmap miniatura;
        public final long bytes;

        Foto(File archivo, Bitmap miniatura, long bytes) {
            this.archivo = archivo;
            this.miniatura = miniatura;
            this.bytes = bytes;
        }
    }

    /** Coordenadas tomadas del GPS o de la red. */
    public static final class Ubicacion {
        public final double latitud;
        public final double longitud;
        /** Precisión en metros. */
        public final float precision;

        public Ubicacion(double latitud, double longitud, float precision) {
            this.latitud = latitud;
            this.longitud = longitud;
            this.precision = precision;
        }
    }

    /** Mensaje de un solo uso: un giro de pantalla no lo vuelve a mostrar. */
    public static final class Evento<T> {
        private final T valor;
        private boolean consumido;

        Evento(T valor) {
            this.valor = valor;
        }

        /** Devuelve el valor la primera vez; después, null. */
        public T consumir() {
            if (consumido) return null;
            consumido = true;
            return valor;
        }
    }

    private final Contenedor contenedor;
    private String proyectoId;
    private String proyectoNombre;
    private String linea;
    private boolean iniciado;
    private boolean intentoUbicacionAutomatica;
    private File capturaPendiente;

    private final MutableLiveData<OffsetDateTime> fecha = new MutableLiveData<>();
    private final MutableLiveData<Foto> foto = new MutableLiveData<>();
    private final MutableLiveData<Boolean> procesandoFoto = new MutableLiveData<>(false);
    private final MutableLiveData<String> errorFoto = new MutableLiveData<>();
    private final MutableLiveData<Ubicacion> ubicacion = new MutableLiveData<>();
    private final MutableLiveData<Boolean> buscandoUbicacion = new MutableLiveData<>(false);
    private final MutableLiveData<String> errorUbicacion = new MutableLiveData<>();
    private final MutableLiveData<Boolean> guardando = new MutableLiveData<>(false);
    private final MutableLiveData<Evento<String>> guardado = new MutableLiveData<>();
    private final MutableLiveData<Evento<String>> errorGuardar = new MutableLiveData<>();

    public RegistrarAvanceViewModel(@NonNull Application aplicacion) {
        super(aplicacion);
        contenedor = BoviumApp.de(aplicacion);
        fecha.setValue(ahoraRedondeado());
    }

    /** Guarda los datos del proyecto la primera vez; después no cambian. */
    public void iniciar(String proyectoId, String proyectoNombre, String linea) {
        if (iniciado) return;
        iniciado = true;
        this.proyectoId = proyectoId;
        this.proyectoNombre = proyectoNombre;
        this.linea = linea;
    }

    public String proyectoId() { return proyectoId; }
    public String proyectoNombre() { return proyectoNombre; }
    public String linea() { return linea; }

    // Fecha de medición

    public MutableLiveData<OffsetDateTime> fecha() { return fecha; }

    /** Cambia el día y conserva la hora. */
    public void cambiarDia(LocalDate dia) {
        fecha.setValue(combinar(dia, fecha.getValue().toLocalTime()));
    }

    /** Cambia la hora y conserva el día. */
    public void cambiarHora(int hora, int minuto) {
        fecha.setValue(combinar(fecha.getValue().toLocalDate(), LocalTime.of(hora, minuto)));
    }

    private static OffsetDateTime ahoraRedondeado() {
        return OffsetDateTime.now().truncatedTo(ChronoUnit.MINUTES);
    }

    private static OffsetDateTime combinar(LocalDate dia, LocalTime hora) {
        return ZonedDateTime.of(dia, hora, ZoneId.systemDefault())
                .toOffsetDateTime()
                .truncatedTo(ChronoUnit.MINUTES);
    }

    // Foto

    public MutableLiveData<Foto> foto() { return foto; }
    public MutableLiveData<Boolean> procesandoFoto() { return procesandoFoto; }
    public MutableLiveData<String> errorFoto() { return errorFoto; }

    /** Archivo donde la cámara deja la foto sin achicar. Lo guarda para el giro de pantalla. */
    public File nuevaCaptura() {
        File carpeta = carpetaCamara();
        capturaPendiente = new File(carpeta, UUID.randomUUID() + ".jpg");
        return capturaPendiente;
    }

    public File capturaPendiente() { return capturaPendiente; }

    /** Achica la foto que sacó la cámara, en segundo plano. */
    public void procesarCaptura(File capturada) {
        procesandoFoto.setValue(true);
        errorFoto.setValue(null);
        contenedor.ejecutor().execute(() -> {
            try {
                File destino = nuevoDestinoFoto();
                Fotos.achicar(capturada, destino);
                capturada.delete();
                publicarFoto(destino);
            } catch (IOException | RuntimeException e) {
                errorFoto.postValue(getApplication().getString(R.string.foto_error_procesar));
            } finally {
                procesandoFoto.postValue(false);
            }
        });
    }

    /** Copia y achica una foto elegida de la galería, en segundo plano. */
    public void procesarDesdeGaleria(Uri uri) {
        procesandoFoto.setValue(true);
        errorFoto.setValue(null);
        contenedor.ejecutor().execute(() -> {
            try {
                File destino = nuevoDestinoFoto();
                Fotos.copiarDesdeUri(getApplication(), uri, destino);
                publicarFoto(destino);
            } catch (IOException | RuntimeException e) {
                errorFoto.postValue(getApplication().getString(R.string.foto_error_procesar));
            } finally {
                procesandoFoto.postValue(false);
            }
        });
    }

    private void publicarFoto(File destino) {
        foto.postValue(new Foto(destino, Fotos.miniatura(destino, LADO_MINIATURA), destino.length()));
    }

    private File nuevoDestinoFoto() {
        return new File(carpetaCamara(), "listo-" + UUID.randomUUID() + ".jpg");
    }

    private File carpetaCamara() {
        File carpeta = new File(getApplication().getCacheDir(), "camara");
        carpeta.mkdirs();
        return carpeta;
    }

    // Ubicación

    public MutableLiveData<Ubicacion> ubicacion() { return ubicacion; }
    public MutableLiveData<Boolean> buscandoUbicacion() { return buscandoUbicacion; }
    public MutableLiveData<String> errorUbicacion() { return errorUbicacion; }

    /** Devuelve true una sola vez: la búsqueda automática al abrir la pantalla. */
    public boolean puedeBuscarUbicacionAutomatica() {
        if (intentoUbicacionAutomatica || ubicacion.getValue() != null) return false;
        intentoUbicacionAutomatica = true;
        return true;
    }

    /** Llamar desde el hilo principal. */
    public void fijarUbicacion(Ubicacion nueva) {
        errorUbicacion.setValue(null);
        ubicacion.setValue(nueva);
        buscandoUbicacion.setValue(false);
    }

    /** Llamar desde el hilo principal. */
    public void fallaUbicacion(String mensaje) {
        buscandoUbicacion.setValue(false);
        errorUbicacion.setValue(mensaje);
    }

    public void empezarBusquedaUbicacion() {
        errorUbicacion.setValue(null);
        buscandoUbicacion.setValue(true);
    }

    // Guardar

    public MutableLiveData<Boolean> guardando() { return guardando; }
    public MutableLiveData<Evento<String>> guardado() { return guardado; }
    public MutableLiveData<Evento<String>> errorGuardar() { return errorGuardar; }

    /** Encola el avance en el celular (en segundo plano). */
    public void guardar(NuevoAvance avance) {
        guardando.setValue(true);
        contenedor.ejecutor().execute(() -> {
            try {
                String id = contenedor.avances().encolar(avance);
                guardado.postValue(new Evento<>(id));
            } catch (RuntimeException e) {
                errorGuardar.postValue(new Evento<>(getApplication().getString(R.string.avance_no_guardado)));
            } finally {
                guardando.postValue(false);
            }
        });
    }
}
