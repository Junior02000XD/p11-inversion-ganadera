package bo.bovium.app.ui;

import java.text.DecimalFormat;
import java.text.DecimalFormatSymbols;
import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.OffsetDateTime;
import java.time.format.DateTimeFormatter;
import java.time.format.DateTimeParseException;
import java.util.Locale;

/** Formato de montos, porcentajes y fechas para Bolivia. Sin dependencias de Android. */
public final class Formato {

    private static final DateTimeFormatter FECHA = DateTimeFormatter.ofPattern("dd/MM/yyyy", Locale.ROOT);

    private Formato() { }

    /** Separadores fijos (punto para miles, coma decimal), sin importar el idioma del celular. */
    private static DecimalFormat formato(String patron) {
        DecimalFormatSymbols simbolos = new DecimalFormatSymbols(Locale.ROOT);
        simbolos.setGroupingSeparator('.');
        simbolos.setDecimalSeparator(',');
        simbolos.setMinusSign('-');
        DecimalFormat df = new DecimalFormat(patron, simbolos);
        df.setRoundingMode(java.math.RoundingMode.HALF_UP);
        return df;
    }

    /** «Bs 12.500»; con centavos, «Bs 1.234,50». */
    public static String bs(double monto) {
        double redondeado = Math.round(monto * 100) / 100.0;
        boolean entero = redondeado == Math.rint(redondeado);
        return "Bs " + formato(entero ? "#,##0" : "#,##0.00").format(redondeado);
    }

    /** «40,5 %» o «40 %»: una decimal, sin ",0". */
    public static String pct(double valor) {
        double redondeado = Math.round(valor * 10) / 10.0;
        return formato("#,##0.#").format(redondeado) + " %";
    }

    /** «dd/MM/yyyy» desde una fecha ISO con o sin hora y offset. Nulo o inválido: «—». */
    public static String fecha(String iso) {
        if (iso == null || iso.isBlank()) return "—";
        String texto = iso.trim();
        try {
            return OffsetDateTime.parse(texto).toLocalDate().format(FECHA);
        } catch (DateTimeParseException ignorada) {
            // Sigue con los otros formatos.
        }
        try {
            return LocalDateTime.parse(texto).toLocalDate().format(FECHA);
        } catch (DateTimeParseException ignorada) {
            // Sigue con el último formato.
        }
        try {
            return LocalDate.parse(texto).format(FECHA);
        } catch (DateTimeParseException ignorada) {
            return "—";
        }
    }

    /** Nombre de la línea de producción para la UI. */
    public static String linea(String linea) {
        if (linea == null || linea.isBlank()) return "—";
        if ("Lecheria".equals(linea)) return "Lechería";
        return linea;
    }
}
