using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Finance;
using P11.Api.Models.Investments;
using P11.Api.Models.Operations;
using P11.Api.Models.Projects;
using P11.Api.Models.Settlements;
using P11.Api.Services.Finance;
using P11.Api.Services.Notifications;
using P11.Api.Services.Operations;
using P11.Api.Services.Projects;
using P11.Api.Services.Rounds;

namespace P11.Api.Services.Settlements;

/// <summary>RF-23 a RF-25: arma el cálculo con los registros del proyecto, lo guarda, atiende reclamos y paga.</summary>
public class GestorLiquidaciones(
    AppDbContext db, GestorCicloProyecto ciclo, LibroDinero libro, ControlGanado control, IPasarelaPagos pasarela,
    Notificador notificador, TimeProvider reloj, IOptions<PlazosOptions> plazos)
{
    /// <summary>Lo que falta para cerrar el ciclo productivo; null si el proyecto ya se puede declarar vendido.</summary>
    public async Task<string?> ObtenerPendienteParaVenderAsync(Guid proyectoId, CancellationToken ct)
    {
        if (!await db.Ventas.AnyAsync(v => v.ProyectoId == proyectoId && v.FechaAnulacion == null, ct))
            return "Registra al menos una venta con su factura.";
        var existencias = await control.CalcularAsync(proyectoId, ct);
        if (existencias.Vivas != 0)
            return $"Quedan {existencias.Vivas} cabezas sin vender ni justificar con una incidencia.";
        var incidencias = await db.Incidencias.Where(i => i.ProyectoId == proyectoId).ToListAsync(ct);
        if (incidencias.Any(i => i.EstaAbierta)) return "Hay incidencias abiertas: el analista tiene que resolverlas primero.";
        if (incidencias.Any(i => i.Reclamo?.Estado == EstadoReclamoSeguro.Presentado)) return "Hay un reclamo al seguro sin respuesta.";
        return null;
    }

    /// <summary>La cuenta con los datos de hoy (no guarda nada).</summary>
    public async Task<CalculoLiquidacion> CalcularAsync(ProyectoGanadero proyecto, CancellationToken ct)
    {
        var ventas = await db.Ventas.Where(v => v.ProyectoId == proyecto.Id && v.FechaAnulacion == null).OrderBy(v => v.Fecha).ToListAsync(ct);
        var gastos = await db.Gastos.Where(g => g.ProyectoId == proyecto.Id && g.FechaAnulacion == null).ToListAsync(ct);
        var lotes = await db.Lotes.Where(l => l.ProyectoId == proyecto.Id).ToListAsync(ct);
        var incidencias = await db.Incidencias.Where(i => i.ProyectoId == proyecto.Id && i.Estado == EstadoIncidencia.Validada).ToListAsync(ct);

        var ingresos = new GrupoConceptos("Ingresos");
        foreach (var grupo in ventas.GroupBy(v => v.Tipo))
            ingresos.Agregar(grupo.Key == TipoVenta.Leche ? "Venta de leche" : "Venta de ganado", grupo.Sum(v => v.MontoBs));
        var indemnizado = incidencias.Sum(i => i.Reclamo?.MontoIndemnizadoBs ?? 0);
        if (indemnizado > 0) ingresos.Agregar("Indemnizaciones del seguro", indemnizado);

        var costos = new GrupoConceptos("Costos").Agregar("Compra de ganado", lotes.Sum(l => l.CostoTotalBs));
        foreach (var grupo in gastos.GroupBy(g => g.Categoria))
            costos.Agregar(TextosNegocio.ObtenerCategoria(grupo.Key), grupo.Sum(g => g.MontoBs));

        var perdidas = new GrupoConceptos("Pérdidas (gastos por incidencias)");
        foreach (var i in incidencias.Where(i => i.GastoExtraordinarioBs > 0))
            perdidas.Agregar($"{i.Tipo} del {i.FechaOcurrencia:dd/MM/yyyy}", i.GastoExtraordinarioBs);

        return new CalculoLiquidacion(ingresos, costos, perdidas, proyecto.ComisionPct ?? 0, proyecto.ParticipacionProductorPct);
    }

    /// <summary>RF-23: guarda la liquidación calculada (versión nueva) y pasa el proyecto a «En liquidación».</summary>
    public async Task<Liquidacion> CrearAsync(ProyectoGanadero proyecto, string correo, CancellationToken ct)
    {
        var aportes = await ObtenerAportesAsync(proyecto.Id, ct);
        var version = await db.Liquidaciones.Where(l => l.ProyectoId == proyecto.Id).CountAsync(ct) + 1;
        var liquidacion = Liquidacion.Crear(proyecto.Id, version, await CalcularAsync(proyecto, ct), aportes, correo, reloj.GetUtcNow());
        db.Liquidaciones.Add(liquidacion);
        await ciclo.EjecutarAsync(new IniciarLiquidacionProyecto(proyecto.Id, correo, $"Liquidación versión {version}."), ct);
        return liquidacion;
    }

    /// <summary>La versión que vale hoy (la última no reemplazada).</summary>
    public Task<Liquidacion?> ObtenerVigenteAsync(Guid proyectoId, CancellationToken ct) =>
        db.Liquidaciones.Where(l => l.ProyectoId == proyectoId && l.Estado != EstadoLiquidacion.Reemplazada)
            .OrderByDescending(l => l.Version).FirstOrDefaultAsync(ct);

    public async Task AprobarAsync(Liquidacion liquidacion, ProyectoGanadero proyecto, string correo, CancellationToken ct)
    {
        liquidacion.Aprobar(correo, reloj.GetUtcNow(), plazos.Value.DiasReclamo);
        await db.SaveChangesAsync(ct);
        var hasta = HoraLocal.Formatear(liquidacion.FechaLimiteReclamo, "dd/MM/yyyy HH:mm");
        await notificador.AvisarInversionistasAsync(proyecto.Id, (canal, i) =>
            new AvisoLiquidacionAprobada(canal, proyecto.Nombre, liquidacion.Pagos.First(p => p.InversionId == i.Id).MontoBs, hasta), ct);
    }

    /// <summary>Devuelve las cuentas al productor: esta versión queda como evidencia y habrá que calcular otra.</summary>
    public async Task DevolverAsync(Liquidacion? liquidacion, ProyectoGanadero proyecto, string motivo, string correo, CancellationToken ct)
    {
        liquidacion?.Reemplazar();
        await ciclo.EjecutarAsync(new ReabrirEjecucionProyecto(proyecto.Id, correo, motivo), ct);
    }

    public async Task ReclamarAsync(Liquidacion liquidacion, PagoLiquidacion pago, string motivo, CancellationToken ct)
    {
        liquidacion.RegistrarReclamo(pago, motivo, reloj.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    /// <summary>RF-24: improcedente → sigue; procedente → las cuentas vuelven al productor y se recalcula.</summary>
    public async Task ResponderReclamoAsync(Liquidacion liquidacion, PagoLiquidacion pago, ProyectoGanadero proyecto, bool procedente, string respuesta, string correo, CancellationToken ct)
    {
        if (procedente)
        {
            pago.ResponderReclamo(true, respuesta, correo, reloj.GetUtcNow());
            await DevolverAsync(liquidacion, proyecto, $"Reclamo procedente: {respuesta}", correo, ct);
        }
        else
        {
            liquidacion.RechazarReclamo(pago, respuesta, correo, reloj.GetUtcNow());
            await db.SaveChangesAsync(ct);
        }
        var inversion = await db.Inversiones.FindAsync([pago.InversionId], ct);
        await notificador.AvisarUsuarioAsync(inversion!.InversionistaId, canal => new AvisoNovedad(canal, proyecto.Nombre,
            procedente ? "tu reclamo fue aceptado" : "respondimos tu reclamo", respuesta), ct);
    }

    /// <summary>RF-25: conformidad (el OTP ya se validó) y, si la liquidación está firme, cobro inmediato.</summary>
    public async Task DarConformidadAsync(Liquidacion liquidacion, PagoLiquidacion pago, ProyectoGanadero proyecto, string banco, string cuenta, CancellationToken ct)
    {
        if (liquidacion.Estado is not (EstadoLiquidacion.Aprobada or EstadoLiquidacion.Firme))
            throw new ReglaNegocioException(liquidacion.Estado == EstadoLiquidacion.EnReclamo
                ? "Hay un reclamo en revisión: los pagos esperan hasta que se resuelva."
                : "La liquidación todavía no está aprobada.");
        pago.DarConformidad(banco, cuenta, reloj.GetUtcNow());
        await AvanzarAsync(liquidacion, proyecto, ct);
    }

    /// <summary>Lo usa el servicio de fondo: liquidaciones aprobadas cuyo plazo de reclamo terminó.</summary>
    public async Task<int> RevisarPlazosAsync(CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow();
        var vencidas = await db.Liquidaciones.Where(l => l.Estado == EstadoLiquidacion.Aprobada && l.FechaLimiteReclamo < ahora).ToListAsync(ct);
        foreach (var l in vencidas)
            await AvanzarAsync(l, (await db.Proyectos.FindAsync([l.ProyectoId], ct))!, ct);
        return vencidas.Count;
    }

    /// <summary>Deja firme, paga a los conformes y, si cobraron todos, da por liquidado el proyecto.</summary>
    private async Task AvanzarAsync(Liquidacion liquidacion, ProyectoGanadero proyecto, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow();
        if (liquidacion.MarcarFirmeSiCorresponde(ahora))
        {
            if (liquidacion.ComisionBs > 0)
                libro.Registrar(proyecto.Id, TipoMovimiento.ComisionPlataforma, liquidacion.ComisionBs, $"Comisión de la liquidación v{liquidacion.Version}");
            if (liquidacion.ParteProductorBs > 0)
                libro.Registrar(proyecto.Id, TipoMovimiento.PagoProductor, liquidacion.ParteProductorBs, $"Parte del productor, liquidación v{liquidacion.Version}");
        }

        var procesados = new List<PagoLiquidacion>();
        if (liquidacion.Estado == EstadoLiquidacion.Firme)
            foreach (var pago in liquidacion.Pagos.Where(p => p.Estado == EstadoPagoLiquidacion.Conforme).ToList())
            {
                await PagarAsync(pago, proyecto, ct);
                procesados.Add(pago);
            }

        if (liquidacion.MarcarPagadaSiCorresponde(ahora))
            await ciclo.EjecutarAsync(new FinalizarLiquidacionProyecto(proyecto.Id, GestorRondas.Sistema, "Todos los inversionistas cobraron."), ct);
        else
            await db.SaveChangesAsync(ct);

        foreach (var pago in procesados)
        {
            var inversion = await db.Inversiones.FindAsync([pago.InversionId], ct);
            await notificador.AvisarUsuarioAsync(inversion!.InversionistaId,
                canal => new AvisoPagoLiquidacion(canal, proyecto.Nombre, pago.MontoBs, pago.CodigoConstancia, pago.MotivoFallo), ct);
        }
    }

    private async Task PagarAsync(PagoLiquidacion pago, ProyectoGanadero proyecto, CancellationToken ct)
    {
        var resultado = await pasarela.TransferirAsync(pago.Banco!, pago.NumeroCuenta!, pago.MontoBs, ct);
        if (!resultado.Exitosa)
        {
            pago.MarcarFallido(resultado.Motivo!);
            return;
        }
        pago.MarcarPagado(resultado.Referencia!, reloj.GetUtcNow());
        (await db.Inversiones.FindAsync([pago.InversionId], ct))!.MarcarLiquidada();
        if (pago.MontoBs > 0)
            libro.Registrar(proyecto.Id, TipoMovimiento.PagoInversionista, pago.MontoBs, "Pago de liquidación", pago.CodigoConstancia, pago.InversionId);
    }

    private async Task<List<(Guid InversionId, decimal AporteBs)>> ObtenerAportesAsync(Guid proyectoId, CancellationToken ct) =>
        (await db.Inversiones.Where(i => i.ProyectoId == proyectoId && i.Estado == EstadoInversion.Pagada).ToListAsync(ct))
            .Select(i => (i.Id, i.MontoBs)).ToList();
}
