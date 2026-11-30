using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Dossiers;
using P11.Api.Models.Investments;
using P11.Api.Models.Operations;
using P11.Api.Models.Projects;
using P11.Api.Models.Settlements;
using P11.Api.Services.Auth;
using P11.Api.Services.Projects;

namespace P11.Api.Services.Dossiers;

/// <summary>
/// RF-22: director del Builder. Lee las tablas del proyecto y le pasa cada hecho al constructor, que ordena la línea
/// de tiempo. El expediente no tiene tabla: se arma en cada consulta, así siempre coincide con los registros.
/// </summary>
public class ArmadorExpediente(AppDbContext db)
{
    public async Task<VistaExpediente> ArmarAsync(ProyectoGanadero p, ClaimsPrincipal lector, CancellationToken ct)
    {
        IConstructorExpediente constructor = new ConstructorExpediente();
        constructor.AsignarFicha(new ResumenFicha(p.Id, p.Nombre, p.Linea.ToString(), p.MontoRequeridoBs, p.Estado.ToString()));
        void Agregar(TipoEvento tipo, DateTimeOffset fecha, string texto, Guid? documento = null) =>
            constructor.AgregarEvento(new EventoExpediente(p.Id, tipo, fecha, texto, documento));
        string Bs(decimal monto) => FormatoBolivia.FormatearBolivianos(monto);

        if (p.FechaPublicacion is { } publicado)
            Agregar(TipoEvento.Publicacion, publicado, $"Publicado. Meta {Bs(p.MontoRequeridoBs)}, mínimo para arrancar {Bs(p.FinanciamientoMinimoBs)}.");

        // Cada inversionista ve su propio contrato; el resto de los aportes solo se ve como total de la ronda.
        var todos = AccesoProyectos.EsInterno(lector);
        var lectorId = lector.ObtenerIdUsuario();
        var contratos = await db.Inversiones
            .Where(i => i.ProyectoId == p.Id && i.FechaPago != null && (todos || i.InversionistaId == lectorId)).ToListAsync(ct);
        foreach (var i in contratos)
            Agregar(TipoEvento.Contrato, i.FechaPago!.Value, $"Contrato firmado y aporte de {Bs(i.MontoBs)} (constancia {i.CodigoConstancia}).");

        if (p.Ronda is { FechaCierreReal: { } cierre } ronda)
            Agregar(TipoEvento.Ronda, cierre, ronda.Estado == EstadoRonda.Financiada
                ? $"Ronda financiada: se recaudaron {Bs(ronda.MontoRecaudadoBs ?? 0)}."
                : $"Ronda cerrada sin fondos ({Bs(ronda.MontoRecaudadoBs ?? 0)}): se devolvieron los aportes.");

        foreach (var l in await db.Lotes.Where(l => l.ProyectoId == p.Id).ToListAsync(ct))
        {
            Agregar(TipoEvento.Compra, ConvertirADia(l.FechaCompra), $"Compra de {l.CantidadCabezas} cabezas de {FormatoBolivia.FormatearNumero(l.PesoPromedioKg)} kg a {l.Proveedor} por {Bs(l.CostoTotalBs)}.", l.FacturaId);
            foreach (var t in l.Traslados)
                Agregar(TipoEvento.Traslado, ConvertirADia(t.FechaLlegada), $"Traslado con guía {t.NumeroGuia}, de {t.Origen} a {t.Destino}: llegaron {t.CabezasRecibidas} de {t.CabezasEnviadas} cabezas.", t.GuiaDocumentoId);
        }

        foreach (var a in await db.Avances.Where(a => a.ProyectoId == p.Id && a.Estado != EstadoAvance.Descartado).ToListAsync(ct))
            Agregar(TipoEvento.Avance, a.FechaMedicion, $"{a.CabezasVivas} cabezas, " + (a.PesoPromedioKg is { } kg
                ? $"{FormatoBolivia.FormatearNumero(kg)} kg promedio" : $"{FormatoBolivia.FormatearNumero(a.LitrosPorDia ?? 0)} litros por día")
                + (a.Estado == EstadoAvance.Observado ? " (observado, en revisión)." : "."), a.FotoId);

        foreach (var i in await db.Incidencias.Where(i => i.ProyectoId == p.Id && i.Estado != EstadoIncidencia.Descartada).ToListAsync(ct))
        {
            Agregar(TipoEvento.Incidencia, ConvertirADia(i.FechaOcurrencia), $"{i.Tipo}: {i.Descripcion} ({i.CabezasAfectadas} cabezas).", i.EvidenciaId);
            if (i.Reclamo is { } r)
                Agregar(TipoEvento.ReclamoSeguro, r.FechaResolucion ?? r.FechaPresentacion, r.Estado switch
                {
                    EstadoReclamoSeguro.Pagado => $"{r.Aseguradora} pagó {Bs(r.MontoIndemnizadoBs ?? 0)}.",
                    EstadoReclamoSeguro.Rechazado => $"{r.Aseguradora} rechazó el reclamo.",
                    _ => $"Reclamo de {Bs(r.MontoReclamadoBs)} presentado a {r.Aseguradora}.",
                }, i.CertificadoId);
        }

        foreach (var g in await db.Gastos.Where(g => g.ProyectoId == p.Id && g.FechaAnulacion == null).ToListAsync(ct))
            Agregar(TipoEvento.Gasto, ConvertirADia(g.Fecha), $"{TextosNegocio.ObtenerCategoria(g.Categoria)}: {g.Descripcion}, {Bs(g.MontoBs)}.", g.ComprobanteId);

        var ventas = await db.Ventas.Where(v => v.ProyectoId == p.Id && v.FechaAnulacion == null).ToListAsync(ct);
        foreach (var v in ventas)
            Agregar(TipoEvento.Venta, ConvertirADia(v.Fecha), $"Venta de {FormatoBolivia.FormatearNumero(v.Cantidad)} {(v.Tipo == TipoVenta.Leche ? "litros" : "cabezas")} a {v.Comprador} por {Bs(v.MontoBs)} (factura {v.NumeroFactura}).", v.FacturaId);

        foreach (var l in await db.Liquidaciones.Where(l => l.ProyectoId == p.Id).ToListAsync(ct))
            Agregar(TipoEvento.Liquidacion, l.FechaPago ?? l.FechaAprobacion ?? l.FechaCalculo,
                $"Liquidación v{l.Version} ({l.Estado}): utilidad neta {Bs(l.UtilidadNetaBs)}.");

        foreach (var d in await db.Documentos.Where(d => d.ProyectoId == p.Id).ToListAsync(ct))
            constructor.AgregarDocumento(new ReferenciaDocumento(d.Id, p.Id, d.Tipo.ToString(), d.FechaCarga));

        if (p.Estado == EstadoProyecto.Liquidado) constructor.MarcarVersionCierre();
        return constructor.Construir();
    }

    /// <summary>Una fecha sin hora va al mediodía de Bolivia, para que no cambie de día al mostrarla.</summary>
    private static DateTimeOffset ConvertirADia(DateOnly fecha) => new(fecha.ToDateTime(new TimeOnly(12, 0)), TimeSpan.FromHours(-4));
}
