package bo.bovium.app.ui.productor;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertNotNull;
import static org.junit.Assert.assertNull;
import static org.junit.Assert.assertTrue;

import org.junit.Test;

import bo.bovium.app.modelo.NuevoAvance;

public class FormularioAvanceTest {

    @Test
    public void laFabricaEligeLaSubclasePorLinea() {
        assertTrue(FormularioAvance.para("Engorde") instanceof FormularioAvance.Engorde);
        assertTrue(FormularioAvance.para("Lecheria") instanceof FormularioAvance.Lecheria);
    }

    @Test
    public void engordeRechazaPesoFueraDeRango() {
        FormularioAvance f = FormularioAvance.para("Engorde");
        assertNotNull(f.validarMedida(0.5));
        assertNotNull(f.validarMedida(null));
    }

    @Test
    public void engordeAceptaPesoYLoGuardaEnPeso() {
        FormularioAvance f = FormularioAvance.para("Engorde");
        assertNull(f.validarMedida(412.5));

        NuevoAvance a = new NuevoAvance();
        f.aplicar(a, 412.5);
        assertEquals(412.5, a.pesoPromedioKg, 0.0001);
        assertNull(a.litrosPorDia);
    }

    @Test
    public void lecheriaGuardaLitrosYDejaElPesoVacio() {
        FormularioAvance f = FormularioAvance.para("Lecheria");
        assertNull(f.validarMedida(450.0));

        NuevoAvance a = new NuevoAvance();
        f.aplicar(a, 450.0);
        assertEquals(450.0, a.litrosPorDia, 0.0001);
        assertNull(a.pesoPromedioKg);
    }

    @Test
    public void observacionesDeMasDe500CaracteresDanError() {
        assertNotNull(FormularioAvance.validarObservaciones("a".repeat(501)));
        assertNull(FormularioAvance.validarObservaciones("a".repeat(500)));
        assertNull(FormularioAvance.validarObservaciones(null));
    }

    @Test
    public void cabezasFueraDeRangoDanError() {
        assertNotNull(FormularioAvance.validarCabezas(null));
        assertNotNull(FormularioAvance.validarCabezas(-1));
        assertNotNull(FormularioAvance.validarCabezas(100_001));
        assertNull(FormularioAvance.validarCabezas(40));
    }
}
