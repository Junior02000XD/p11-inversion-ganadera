package bo.bovium.app.ui.productor;

import android.Manifest;
import android.annotation.SuppressLint;
import android.content.Context;
import android.location.Location;
import android.location.LocationManager;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.text.format.DateFormat;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.widget.TextView;
import android.widget.Toast;

import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.PickVisualMediaRequest;
import androidx.activity.result.contract.ActivityResultContracts;
import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.annotation.StringRes;
import androidx.core.content.ContextCompat;
import androidx.core.content.FileProvider;
import androidx.core.location.LocationManagerCompat;
import androidx.core.os.CancellationSignal;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;
import androidx.navigation.NavOptions;
import androidx.navigation.fragment.NavHostFragment;

import com.google.android.material.datepicker.CalendarConstraints;
import com.google.android.material.datepicker.DateValidatorPointBackward;
import com.google.android.material.datepicker.MaterialDatePicker;
import com.google.android.material.textfield.TextInputEditText;
import com.google.android.material.timepicker.MaterialTimePicker;
import com.google.android.material.timepicker.TimeFormat;

import java.io.File;
import java.time.Instant;
import java.time.LocalDate;
import java.time.OffsetDateTime;
import java.time.ZoneOffset;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

import bo.bovium.app.R;
import bo.bovium.app.databinding.FragmentRegistrarAvanceBinding;
import bo.bovium.app.modelo.NuevoAvance;

/** Formulario para registrar el control del ganado: fecha, medida, foto y ubicación (RF-18). */
public class RegistrarAvanceFragment extends Fragment {

    private static final String TAG_FECHA = "fecha";
    private static final String TAG_HORA = "hora";
    private static final DateTimeFormatter FORMATO_FECHA = DateTimeFormatter.ofPattern("dd/MM/yyyy HH:mm", Locale.ROOT);

    private FragmentRegistrarAvanceBinding binding;
    private RegistrarAvanceViewModel vm;
    private FormularioAvance formulario;

    private final ActivityResultLauncher<Uri> camara = registerForActivityResult(
            new ActivityResultContracts.TakePicture(),
            ok -> {
                File capturada = vm.capturaPendiente();
                if (Boolean.TRUE.equals(ok) && capturada != null) {
                    vm.procesarCaptura(capturada);
                } else if (capturada != null) {
                    capturada.delete();
                }
            });

    private final ActivityResultLauncher<String> permisoCamara = registerForActivityResult(
            new ActivityResultContracts.RequestPermission(),
            concedido -> {
                if (concedido) {
                    lanzarCamara();
                } else {
                    mostrarErrorFoto(R.string.foto_sin_permiso_camara);
                }
            });

    private final ActivityResultLauncher<PickVisualMediaRequest> galeria = registerForActivityResult(
            new ActivityResultContracts.PickVisualMedia(),
            uri -> {
                if (uri != null) vm.procesarDesdeGaleria(uri);
            });

    private final ActivityResultLauncher<String[]> permisosUbicacion = registerForActivityResult(
            new ActivityResultContracts.RequestMultiplePermissions(),
            mapa -> {
                if (Boolean.TRUE.equals(mapa.get(Manifest.permission.ACCESS_FINE_LOCATION))
                        || Boolean.TRUE.equals(mapa.get(Manifest.permission.ACCESS_COARSE_LOCATION))) {
                    buscarUbicacion();
                } else {
                    vm.fallaUbicacion(getString(R.string.ubicacion_sin_permiso));
                }
            });

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup contenedor, @Nullable Bundle estado) {
        binding = FragmentRegistrarAvanceBinding.inflate(inflater, contenedor, false);
        return binding.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View vista, @Nullable Bundle estado) {
        super.onViewCreated(vista, estado);
        vm = new ViewModelProvider(this).get(RegistrarAvanceViewModel.class);
        Bundle argumentos = requireArguments();
        vm.iniciar(
                argumentos.getString(bo.bovium.app.ui.Argumentos.PROYECTO_ID),
                argumentos.getString(bo.bovium.app.ui.Argumentos.PROYECTO_NOMBRE),
                argumentos.getString(bo.bovium.app.ui.Argumentos.LINEA));
        formulario = FormularioAvance.para(vm.linea());

        binding.textoProyecto.setText(vm.proyectoNombre());
        binding.campoMedida.setHint(formulario.etiquetaMedida());
        binding.campoMedida.setHelperText(formulario.ayudaMedida());

        binding.botonFecha.setOnClickListener(v -> mostrarSelectorFecha());
        binding.botonCamara.setOnClickListener(v -> sacarFoto());
        binding.botonGaleria.setOnClickListener(v -> elegirDeGaleria());
        binding.botonUbicacion.setOnClickListener(v -> pedirUbicacion());
        binding.botonGuardar.setOnClickListener(v -> guardar());

        observar();
        reengancharSelectores();

        // Si ya hay permiso, intenta la ubicación una vez al abrir la pantalla.
        if (tieneAccesoUbicacion() && vm.puedeBuscarUbicacionAutomatica()) {
            buscarUbicacion();
        }
    }

    private void observar() {
        var dueno = getViewLifecycleOwner();

        vm.fecha().observe(dueno, f -> binding.botonFecha.setText(f.format(FORMATO_FECHA)));

        vm.foto().observe(dueno, this::mostrarFoto);
        vm.procesandoFoto().observe(dueno, procesando -> {
            binding.progresoFoto.setVisibility(procesando ? View.VISIBLE : View.GONE);
            binding.botonCamara.setEnabled(!procesando);
            binding.botonGaleria.setEnabled(!procesando);
        });
        vm.errorFoto().observe(dueno, msg -> mostrarError(binding.errorFoto, msg));

        vm.ubicacion().observe(dueno, this::mostrarUbicacion);
        vm.buscandoUbicacion().observe(dueno, buscando -> {
            binding.progresoUbicacion.setVisibility(buscando ? View.VISIBLE : View.GONE);
            binding.botonUbicacion.setEnabled(!buscando);
        });
        vm.errorUbicacion().observe(dueno, msg -> mostrarError(binding.errorUbicacion, msg));

        vm.guardando().observe(dueno, guardando -> binding.botonGuardar.setEnabled(!guardando));
        vm.guardado().observe(dueno, evento -> {
            if (evento != null && evento.consumir() != null) {
                Toast.makeText(requireContext(), R.string.avance_guardado, Toast.LENGTH_LONG).show();
                NavOptions opciones = new NavOptions.Builder().setPopUpTo(R.id.proyectosCampo, false).build();
                NavHostFragment.findNavController(this).navigate(R.id.pendientes, null, opciones);
            }
        });
        vm.errorGuardar().observe(dueno, evento -> {
            if (evento != null && evento.consumir() != null) {
                Toast.makeText(requireContext(), R.string.avance_no_guardado, Toast.LENGTH_LONG).show();
            }
        });
    }

    // Fecha

    private void mostrarSelectorFecha() {
        OffsetDateTime actual = vm.fecha().getValue();
        LocalDate dia = actual != null ? actual.toLocalDate() : LocalDate.now();

        CalendarConstraints restricciones = new CalendarConstraints.Builder()
                .setValidator(DateValidatorPointBackward.now())
                .build();
        MaterialDatePicker<Long> selector = MaterialDatePicker.Builder.datePicker()
                .setTitleText(R.string.titulo_selector_fecha)
                .setSelection(dia.atStartOfDay(ZoneOffset.UTC).toInstant().toEpochMilli())
                .setCalendarConstraints(restricciones)
                .build();
        escucharSelectorFecha(selector);
        selector.show(getChildFragmentManager(), TAG_FECHA);
    }

    private void escucharSelectorFecha(MaterialDatePicker<Long> selector) {
        selector.addOnPositiveButtonClickListener(seleccion -> {
            // El selector trabaja en UTC: la fecha elegida viene como medianoche UTC.
            LocalDate elegido = Instant.ofEpochMilli(seleccion).atZone(ZoneOffset.UTC).toLocalDate();
            vm.cambiarDia(elegido);
            mostrarSelectorHora();
        });
    }

    private void mostrarSelectorHora() {
        OffsetDateTime actual = vm.fecha().getValue();
        int hora = actual != null ? actual.getHour() : 0;
        int minuto = actual != null ? actual.getMinute() : 0;

        MaterialTimePicker selector = new MaterialTimePicker.Builder()
                .setTimeFormat(DateFormat.is24HourFormat(requireContext()) ? TimeFormat.CLOCK_24H : TimeFormat.CLOCK_12H)
                .setHour(hora)
                .setMinute(minuto)
                .setTitleText(R.string.titulo_selector_hora)
                .build();
        escucharSelectorHora(selector);
        selector.show(getChildFragmentManager(), TAG_HORA);
    }

    private void escucharSelectorHora(MaterialTimePicker selector) {
        selector.addOnPositiveButtonClickListener(v -> vm.cambiarHora(selector.getHour(), selector.getMinute()));
    }

    /** Tras un giro de pantalla los selectores siguen abiertos, pero sin su escucha: se la vuelve a poner. */
    private void reengancharSelectores() {
        var fragmentoFecha = getChildFragmentManager().findFragmentByTag(TAG_FECHA);
        if (fragmentoFecha instanceof MaterialDatePicker) {
            @SuppressWarnings("unchecked")
            MaterialDatePicker<Long> selector = (MaterialDatePicker<Long>) fragmentoFecha;
            escucharSelectorFecha(selector);
        }
        var fragmentoHora = getChildFragmentManager().findFragmentByTag(TAG_HORA);
        if (fragmentoHora instanceof MaterialTimePicker) {
            escucharSelectorHora((MaterialTimePicker) fragmentoHora);
        }
    }

    // Foto

    private void sacarFoto() {
        if (ContextCompat.checkSelfPermission(requireContext(), Manifest.permission.CAMERA)
                == android.content.pm.PackageManager.PERMISSION_GRANTED) {
            lanzarCamara();
        } else {
            permisoCamara.launch(Manifest.permission.CAMERA);
        }
    }

    private void lanzarCamara() {
        File archivo = vm.nuevaCaptura();
        Uri uri = FileProvider.getUriForFile(
                requireContext(), requireContext().getPackageName() + ".fotos", archivo);
        camara.launch(uri);
    }

    private void elegirDeGaleria() {
        galeria.launch(new PickVisualMediaRequest.Builder()
                .setMediaType(ActivityResultContracts.PickVisualMedia.ImageOnly.INSTANCE)
                .build());
    }

    private void mostrarFoto(RegistrarAvanceViewModel.Foto foto) {
        if (foto == null) {
            binding.miniatura.setVisibility(View.GONE);
            binding.fotoDetalle.setVisibility(View.GONE);
            return;
        }
        if (foto.miniatura != null) {
            binding.miniatura.setImageBitmap(foto.miniatura);
        }
        binding.miniatura.setVisibility(View.VISIBLE);
        String mb = String.format(Locale.ROOT, "%.1f", foto.bytes / 1_000_000.0);
        binding.fotoDetalle.setText(getString(R.string.foto_lista, mb));
        binding.fotoDetalle.setVisibility(View.VISIBLE);
    }

    private void mostrarErrorFoto(@StringRes int mensaje) {
        mostrarError(binding.errorFoto, getString(mensaje));
    }

    // Ubicación

    private boolean tieneAccesoUbicacion() {
        Context contexto = requireContext();
        return ContextCompat.checkSelfPermission(contexto, Manifest.permission.ACCESS_FINE_LOCATION)
                == android.content.pm.PackageManager.PERMISSION_GRANTED
                || ContextCompat.checkSelfPermission(contexto, Manifest.permission.ACCESS_COARSE_LOCATION)
                == android.content.pm.PackageManager.PERMISSION_GRANTED;
    }

    private void pedirUbicacion() {
        if (tieneAccesoUbicacion()) {
            buscarUbicacion();
        } else {
            permisosUbicacion.launch(new String[] {
                Manifest.permission.ACCESS_FINE_LOCATION,
                Manifest.permission.ACCESS_COARSE_LOCATION
            });
        }
    }

    /**
     * Pide una posición fresca a cada proveedor encendido, en orden: fused (combina GPS, Wi-Fi y red móvil; Android 12+),
     * GPS y red. Bajo techo el GPS no tiene señal, pero la red sí. Si ninguno responde, usa la última posición conocida
     * más reciente de cualquiera.
     */
    @SuppressLint("MissingPermission")
    private void buscarUbicacion() {
        if (Boolean.TRUE.equals(vm.buscandoUbicacion().getValue())) return;

        Context contexto = requireContext().getApplicationContext();
        LocationManager lm = (LocationManager) contexto.getSystemService(Context.LOCATION_SERVICE);
        List<String> proveedores = new ArrayList<>();
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) proveedores.add(LocationManager.FUSED_PROVIDER);
        proveedores.add(LocationManager.GPS_PROVIDER);
        proveedores.add(LocationManager.NETWORK_PROVIDER);
        proveedores.removeIf(p -> !lm.isProviderEnabled(p));
        if (proveedores.isEmpty()) {
            vm.fallaUbicacion(getString(R.string.ubicacion_sin_gps));
            return;
        }

        vm.empezarBusquedaUbicacion();
        pedirUbicacion(contexto, lm, proveedores, 0);
    }

    @SuppressLint("MissingPermission")
    private void pedirUbicacion(Context contexto, LocationManager lm, List<String> proveedores, int i) {
        LocationManagerCompat.getCurrentLocation(
                lm,
                proveedores.get(i),
                (CancellationSignal) null,
                ContextCompat.getMainExecutor(contexto),
                location -> {
                    if (location != null) {
                        fijarUbicacion(location);
                    } else if (i + 1 < proveedores.size()) {
                        pedirUbicacion(contexto, lm, proveedores, i + 1);
                    } else {
                        Location ultima = null;
                        for (String p : proveedores) {
                            Location l = lm.getLastKnownLocation(p);
                            if (l != null && (ultima == null || l.getElapsedRealtimeNanos() > ultima.getElapsedRealtimeNanos())) ultima = l;
                        }
                        if (ultima != null) {
                            fijarUbicacion(ultima);
                        } else {
                            vm.fallaUbicacion(contexto.getString(R.string.ubicacion_no_disponible));
                        }
                    }
                });
    }

    private void fijarUbicacion(Location location) {
        vm.fijarUbicacion(new RegistrarAvanceViewModel.Ubicacion(
                location.getLatitude(), location.getLongitude(), location.getAccuracy()));
    }

    private void mostrarUbicacion(RegistrarAvanceViewModel.Ubicacion u) {
        if (u == null) {
            binding.textoUbicacion.setVisibility(View.GONE);
            return;
        }
        String lat = String.format(Locale.ROOT, "%.5f", u.latitud);
        String lon = String.format(Locale.ROOT, "%.5f", u.longitud);
        String precision = String.format(Locale.ROOT, "%.0f", (double) u.precision);
        binding.textoUbicacion.setText(getString(R.string.ubicacion_coordenadas, lat, lon)
                + "\n" + getString(R.string.ubicacion_precision, precision));
        binding.textoUbicacion.setVisibility(View.VISIBLE);
    }

    // Guardar

    private void guardar() {
        binding.campoCabezas.setError(null);
        binding.campoMedida.setError(null);
        binding.campoObservaciones.setError(null);

        String textoCabezas = textoDe(binding.cabezas);
        Integer cabezas = null;
        String errorCabezas = null;
        if (!textoCabezas.isEmpty()) {
            try {
                cabezas = Integer.valueOf(textoCabezas);
            } catch (NumberFormatException e) {
                errorCabezas = getString(R.string.cabezas_error_numero);
            }
        }
        if (errorCabezas == null) errorCabezas = FormularioAvance.validarCabezas(cabezas);

        String textoMedida = textoDe(binding.medida).replace(',', '.');
        Double medida = null;
        String errorMedida = null;
        if (!textoMedida.isEmpty()) {
            try {
                medida = Double.valueOf(textoMedida);
                if (!Double.isFinite(medida)) {
                    medida = null;
                    errorMedida = getString(R.string.medida_error_numero);
                }
            } catch (NumberFormatException e) {
                errorMedida = getString(R.string.medida_error_numero);
            }
        }
        if (errorMedida == null) errorMedida = formulario.validarMedida(medida);

        String observaciones = textoDe(binding.observaciones);
        String errorObservaciones = FormularioAvance.validarObservaciones(observaciones);

        OffsetDateTime fecha = vm.fecha().getValue();
        boolean fechaFutura = fecha != null && fecha.isAfter(OffsetDateTime.now());
        RegistrarAvanceViewModel.Foto foto = vm.foto().getValue();
        RegistrarAvanceViewModel.Ubicacion ubicacion = vm.ubicacion().getValue();

        binding.campoCabezas.setError(errorCabezas);
        binding.campoMedida.setError(errorMedida);
        binding.campoObservaciones.setError(errorObservaciones);
        mostrarError(binding.errorFecha, fechaFutura ? getString(R.string.fecha_futura) : null);
        mostrarError(binding.errorFoto, foto == null ? getString(R.string.foto_falta) : null);
        mostrarError(binding.errorUbicacion, ubicacion == null ? getString(R.string.ubicacion_falta) : null);

        boolean valido = errorCabezas == null && errorMedida == null && errorObservaciones == null
                && !fechaFutura && foto != null && ubicacion != null;
        if (!valido) return;

        NuevoAvance avance = new NuevoAvance();
        avance.proyectoId = vm.proyectoId();
        avance.proyectoNombre = vm.proyectoNombre();
        avance.linea = vm.linea();
        avance.fechaMedicion = fecha.format(java.time.format.DateTimeFormatter.ISO_OFFSET_DATE_TIME);
        avance.cabezasVivas = cabezas;
        formulario.aplicar(avance, medida);
        avance.latitud = ubicacion.latitud;
        avance.longitud = ubicacion.longitud;
        avance.observaciones = observaciones.isEmpty() ? null : observaciones;
        avance.rutaFoto = foto.archivo.getAbsolutePath();
        vm.guardar(avance);
    }

    private static String textoDe(TextInputEditText campo) {
        return campo.getText() == null ? "" : campo.getText().toString().trim();
    }

    /** Muestra u oculta un texto de error debajo de una sección. */
    private static void mostrarError(TextView vista, String mensaje) {
        vista.setText(mensaje);
        vista.setVisibility(mensaje == null || mensaje.isEmpty() ? View.GONE : View.VISIBLE);
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        binding = null;
    }
}
