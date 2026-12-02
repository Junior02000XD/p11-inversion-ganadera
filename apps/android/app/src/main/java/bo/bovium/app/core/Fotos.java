package bo.bovium.app.core;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.media.ExifInterface;
import android.net.Uri;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;

/** Achica las fotos de evidencia para que entren en el límite de la API (5 MB) y ocupen poco en la cola. */
public final class Fotos {

    /** Hasta este tamaño y JPEG, la foto se copia tal cual. */
    private static final long LIMITE_SIN_CAMBIOS = 1_500_000L;
    private static final int LADO_MAXIMO = 2000;
    private static final int CALIDAD_JPEG = 82;

    private Fotos() { }

    /** Deja en {@code destino} una versión liviana de {@code origen} (JPEG, lado mayor ≤ 2000 px). */
    public static File achicar(File origen, File destino) throws IOException {
        destino.getParentFile().mkdirs();
        if (origen.length() <= LIMITE_SIN_CAMBIOS && esJpeg(origen)) {
            Files.copy(origen.toPath(), destino.toPath(), StandardCopyOption.REPLACE_EXISTING);
            return destino;
        }

        BitmapFactory.Options medidas = new BitmapFactory.Options();
        medidas.inJustDecodeBounds = true;
        BitmapFactory.decodeFile(origen.getAbsolutePath(), medidas);
        if (medidas.outWidth <= 0 || medidas.outHeight <= 0) {
            throw new IOException("No es una imagen válida");
        }

        BitmapFactory.Options opciones = new BitmapFactory.Options();
        opciones.inSampleSize = muestraPara(medidas.outWidth, medidas.outHeight, LADO_MAXIMO);
        Bitmap bitmap = BitmapFactory.decodeFile(origen.getAbsolutePath(), opciones);
        if (bitmap == null) {
            throw new IOException("No se pudo leer la foto");
        }

        Bitmap orientado = aplicarOrientacion(bitmap, leerOrientacion(origen));
        int[] medida = medidaDestino(orientado.getWidth(), orientado.getHeight(), LADO_MAXIMO);
        Bitmap escalada = orientado;
        if (medida[0] != orientado.getWidth() || medida[1] != orientado.getHeight()) {
            escalada = Bitmap.createScaledBitmap(orientado, medida[0], medida[1], true);
        }

        try (FileOutputStream salida = new FileOutputStream(destino)) {
            if (!escalada.compress(Bitmap.CompressFormat.JPEG, CALIDAD_JPEG, salida)) {
                throw new IOException("No se pudo guardar la foto");
            }
        } finally {
            if (escalada != orientado) escalada.recycle();
            if (orientado != bitmap) orientado.recycle();
            bitmap.recycle();
        }
        return destino;
    }

    /** Copia una foto elegida de la galería y la achica igual que las de la cámara. */
    public static File copiarDesdeUri(Context contexto, Uri uri, File destino) throws IOException {
        destino.getParentFile().mkdirs();
        File temporal = new File(destino.getParentFile(), destino.getName() + ".orig");
        try (InputStream entrada = contexto.getContentResolver().openInputStream(uri)) {
            if (entrada == null) throw new IOException("No se pudo abrir la foto");
            Files.copy(entrada, temporal.toPath(), StandardCopyOption.REPLACE_EXISTING);
            return achicar(temporal, destino);
        } finally {
            temporal.delete();
        }
    }

    /** Miniatura para mostrar en pantalla, con lado mayor de al menos {@code lado} px. */
    public static Bitmap miniatura(File archivo, int lado) {
        BitmapFactory.Options medidas = new BitmapFactory.Options();
        medidas.inJustDecodeBounds = true;
        BitmapFactory.decodeFile(archivo.getAbsolutePath(), medidas);
        BitmapFactory.Options opciones = new BitmapFactory.Options();
        opciones.inSampleSize = muestraPara(medidas.outWidth, medidas.outHeight, lado);
        return BitmapFactory.decodeFile(archivo.getAbsolutePath(), opciones);
    }

    /** Ancho y alto escalados con la misma proporción, o los originales si ya entran en {@code maximo}. */
    public static int[] medidaDestino(int ancho, int alto, int maximo) {
        int mayor = Math.max(ancho, alto);
        if (mayor <= maximo) {
            return new int[] {ancho, alto};
        }
        double escala = (double) maximo / mayor;
        return new int[] {
            Math.max(1, (int) Math.round(ancho * escala)),
            Math.max(1, (int) Math.round(alto * escala))
        };
    }

    /** Potencia de 2 más grande que deja el lado mayor ≥ {@code lado} (decodificación más liviana). */
    private static int muestraPara(int ancho, int alto, int lado) {
        int mayor = Math.max(ancho, alto);
        int muestra = 1;
        while (mayor / (muestra * 2) >= lado) {
            muestra *= 2;
        }
        return muestra;
    }

    private static boolean esJpeg(File archivo) throws IOException {
        try (InputStream in = new FileInputStream(archivo)) {
            return in.read() == 0xFF && in.read() == 0xD8 && in.read() == 0xFF;
        }
    }

    private static int leerOrientacion(File archivo) throws IOException {
        ExifInterface exif = new ExifInterface(archivo);
        return exif.getAttributeInt(ExifInterface.TAG_ORIENTATION, ExifInterface.ORIENTATION_NORMAL);
    }

    /** Gira o espeja la imagen según el EXIF de la cámara. Devuelve la misma instancia si no hace falta. */
    private static Bitmap aplicarOrientacion(Bitmap bitmap, int orientacion) {
        Matrix m = new Matrix();
        switch (orientacion) {
            case ExifInterface.ORIENTATION_ROTATE_90:
                m.setRotate(90);
                break;
            case ExifInterface.ORIENTATION_ROTATE_180:
                m.setRotate(180);
                break;
            case ExifInterface.ORIENTATION_ROTATE_270:
                m.setRotate(-90);
                break;
            case ExifInterface.ORIENTATION_FLIP_HORIZONTAL:
                m.setScale(-1, 1);
                break;
            case ExifInterface.ORIENTATION_FLIP_VERTICAL:
                m.setRotate(180);
                m.postScale(-1, 1);
                break;
            case ExifInterface.ORIENTATION_TRANSPOSE:
                m.setRotate(90);
                m.postScale(-1, 1);
                break;
            case ExifInterface.ORIENTATION_TRANSVERSE:
                m.setRotate(-90);
                m.postScale(-1, 1);
                break;
            default:
                return bitmap;
        }
        return Bitmap.createBitmap(bitmap, 0, 0, bitmap.getWidth(), bitmap.getHeight(), m, true);
    }
}
