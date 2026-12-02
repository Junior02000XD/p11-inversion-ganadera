package bo.bovium.app.ui.productor;

import bo.bovium.app.modelo.NuevoAvance;
import bo.bovium.app.modelo.ProyectoEnCampo;

/**
 * Factory Method (como la fábrica de RF-07 en la API): según la línea del proyecto,
 * el formulario pide peso promedio (Engorde) o litros por día (Lechería).
 * Java puro, sin Android, para probarlo en la JVM.
 */
public abstract class FormularioAvance {

    static final int MAX_OBSERVACIONES = 500;
    static final int MAX_CABEZAS = 100_000;

    FormularioAvance() { }

    /** Elige la subclase según la línea del proyecto. */
    public static FormularioAvance para(String linea) {
        if (ProyectoEnCampo.LECHERIA.equals(linea)) {
            return new Lecheria();
        }
        return new Engorde();
    }

    public abstract String etiquetaMedida();

    public abstract String ayudaMedida();

    /** Null si el valor sirve; si no, el mensaje de error. */
    public abstract String validarMedida(Double valor);

    /** Guarda el valor en el campo que corresponde de {@code avance}. */
    public abstract void aplicar(NuevoAvance avance, Double valor);

    public static String validarCabezas(Integer cabezas) {
        if (cabezas == null) return "Indica las cabezas vivas.";
        if (cabezas < 0 || cabezas > MAX_CABEZAS) return "Entre 0 y 100.000 cabezas.";
        return null;
    }

    public static String validarObservaciones(String texto) {
        if (texto != null && texto.length() > MAX_OBSERVACIONES) {
            return "Máximo 500 caracteres.";
        }
        return null;
    }

    /** Engorde: peso promedio por animal, en kilos. */
    public static final class Engorde extends FormularioAvance {
        @Override
        public String etiquetaMedida() { return "Peso promedio (kg)"; }

        @Override
        public String ayudaMedida() { return "Entre 1 y 2.000 kg"; }

        @Override
        public String validarMedida(Double valor) {
            if (valor == null) return "Indica el peso promedio.";
            if (valor < 1 || valor > 2000) return "Entre 1 y 2.000 kg.";
            return null;
        }

        @Override
        public void aplicar(NuevoAvance avance, Double valor) {
            avance.pesoPromedioKg = valor;
        }
    }

    /** Lechería: producción total del día, en litros. */
    public static final class Lecheria extends FormularioAvance {
        @Override
        public String etiquetaMedida() { return "Litros por día"; }

        @Override
        public String ayudaMedida() { return "Producción total del día"; }

        @Override
        public String validarMedida(Double valor) {
            if (valor == null) return "Indica los litros por día.";
            if (valor < 0 || valor > 1_000_000) return "Entre 0 y 1.000.000 litros.";
            return null;
        }

        @Override
        public void aplicar(NuevoAvance avance, Double valor) {
            avance.litrosPorDia = valor;
        }
    }
}
