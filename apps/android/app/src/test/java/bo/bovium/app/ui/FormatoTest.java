package bo.bovium.app.ui;

import static org.junit.Assert.assertEquals;

import org.junit.Test;

public class FormatoTest {

    @Test
    public void bsSinCentavosUsaPuntoDeMiles() {
        assertEquals("Bs 12.500", Formato.bs(12500));
        assertEquals("Bs 100.000", Formato.bs(100000));
        assertEquals("Bs 0", Formato.bs(0));
    }

    @Test
    public void bsConCentavosUsaComaDecimal() {
        assertEquals("Bs 1.234,50", Formato.bs(1234.5));
        assertEquals("Bs 2.719,20", Formato.bs(2719.2));
    }

    @Test
    public void pctUnaDecimalSinCeroFinal() {
        assertEquals("40,5 %", Formato.pct(40.5));
        assertEquals("40 %", Formato.pct(40.0));
        assertEquals("12,5 %", Formato.pct(12.5));
    }

    @Test
    public void fechaConOffset() {
        assertEquals("02/12/2026", Formato.fecha("2026-12-02T10:15:00-04:00"));
    }

    @Test
    public void fechaSoloDia() {
        assertEquals("05/01/2027", Formato.fecha("2027-01-05"));
    }

    @Test
    public void fechaVaciaOInvalida() {
        assertEquals("—", Formato.fecha(null));
        assertEquals("—", Formato.fecha("  "));
        assertEquals("—", Formato.fecha("no es fecha"));
    }

    @Test
    public void lineas() {
        assertEquals("Engorde", Formato.linea("Engorde"));
        assertEquals("Lechería", Formato.linea("Lecheria"));
    }
}
