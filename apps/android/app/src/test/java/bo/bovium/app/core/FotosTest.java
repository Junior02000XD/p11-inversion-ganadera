package bo.bovium.app.core;

import static org.junit.Assert.assertArrayEquals;

import org.junit.Test;

public class FotosTest {

    @Test
    public void reduceElLadoMayorYRespetaLaProporcion() {
        assertArrayEquals(new int[] {2000, 1500}, Fotos.medidaDestino(4000, 3000, 2000));
    }

    @Test
    public void noTocaUnaImagenQueYaEntra() {
        assertArrayEquals(new int[] {1000, 800}, Fotos.medidaDestino(1000, 800, 2000));
    }

    @Test
    public void redondeaElLadoMenorAlEscalarVertical() {
        assertArrayEquals(new int[] {667, 2000}, Fotos.medidaDestino(1500, 4500, 2000));
    }
}
