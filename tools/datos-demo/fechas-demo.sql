-- Reparte en los últimos meses lo que cargó cargar-demo.mjs (la API registra todo con la fecha de hoy).
-- Solo cambia fechas. Correrlo una vez, después de la carga. Con sqlcmd hace falta -I.
SET NOCOUNT ON;
-- Días entre la publicación y hoy, según el estado. El cierre de la ronda es 15 días después de publicar.
-- Por nombre van solo los casos especiales: los que deben cerrar sin fondos (fecha límite ya vencida) y uno a punto de cerrar.
DECLARE @p TABLE (Id uniqueidentifier, Dias int);
INSERT @p SELECT Id, CASE
    WHEN Nombre IN (N'Engorde Ascensión', N'Engorde Puerto Suárez') THEN 31
    WHEN Nombre = N'Tambo Santa Rosa' THEN 25
    WHEN Estado = 'EnLiquidacion' THEN 350 WHEN Estado = 'Liquidado' THEN 310 WHEN Estado = 'Vendido' THEN 280
    WHEN Estado = 'EnEjecucion' THEN 115 WHEN Estado = 'EnCompraYTraslado' THEN 22 WHEN Estado = 'EnFinanciamiento' THEN 9
    ELSE 4 END FROM Proyectos;

UPDATE x SET FechaPublicacion = DATEADD(DAY, -p.Dias, FechaPublicacion), FechaCreacion = DATEADD(DAY, -p.Dias - 5, FechaCreacion) FROM Proyectos x JOIN @p p ON p.Id = x.Id;
UPDATE x SET FechaApertura = DATEADD(DAY, -p.Dias, FechaApertura), FechaCierrePrevista = DATEADD(DAY, -p.Dias, FechaCierrePrevista),
    FechaCierreReal = DATEADD(DAY, 15 - p.Dias, FechaCierreReal) FROM RondasFinanciamiento x JOIN @p p ON p.Id = x.ProyectoId;
-- Aportes: entre 3 y 12 días después de publicar.
UPDATE x SET FechaCreacion = DATEADD(DAY, d, FechaCreacion), FechaLimiteReserva = DATEADD(DAY, d, FechaLimiteReserva),
    FechaFirmaContrato = DATEADD(DAY, d, FechaFirmaContrato), FechaPago = DATEADD(DAY, d, FechaPago)
FROM (SELECT i.*, -p.Dias + 3 + 4 * (ROW_NUMBER() OVER (PARTITION BY i.ProyectoId ORDER BY i.FechaPago) - 1) AS d FROM Inversiones i JOIN @p p ON p.Id = i.ProyectoId) x;
UPDATE m SET Fecha = i.FechaPago FROM MovimientosDinero m JOIN Inversiones i ON i.Id = m.InversionId WHERE m.Tipo = 'Aporte';
UPDATE x SET FechaVisita = DATEADD(DAY, -p.Dias, FechaVisita), FechaRegistro = DATEADD(DAY, -p.Dias, FechaRegistro) FROM EvaluacionesTecnicas x JOIN @p p ON p.Id = x.ProyectoId;

-- Bitácora: cada paso con la fecha de su hecho.
UPDATE h SET Fecha = CASE h.Accion
    WHEN N'Enviar a revisión' THEN DATEADD(DAY, -p.Dias - 2, h.Fecha)
    WHEN N'Cerrar ronda' THEN DATEADD(DAY, 15 - p.Dias, h.Fecha)
    WHEN N'Iniciar ejecución' THEN (SELECT DATEADD(DAY, 1, CAST(MAX(t.FechaLlegada) AS datetimeoffset)) FROM TrasladosGanado t JOIN LotesGanado l ON l.Id = t.LoteId WHERE l.ProyectoId = h.ProyectoId)
    WHEN N'Declarar vendido' THEN DATEADD(DAY, 1, CAST((SELECT MAX(v.Fecha) FROM VentasProyecto v WHERE v.ProyectoId = h.ProyectoId) AS datetimeoffset))
    WHEN N'Calcular liquidación' THEN DATEADD(DAY, 2, CAST((SELECT MAX(v.Fecha) FROM VentasProyecto v WHERE v.ProyectoId = h.ProyectoId) AS datetimeoffset))
    WHEN N'Liquidar' THEN DATEADD(DAY, 9, CAST((SELECT MAX(v.Fecha) FROM VentasProyecto v WHERE v.ProyectoId = h.ProyectoId) AS datetimeoffset))
    ELSE DATEADD(DAY, -p.Dias, h.Fecha) END
FROM HistorialProyectos h JOIN @p p ON p.Id = h.ProyectoId;

-- Operación: lo registrado coincide con el día en que pasó.
UPDATE LotesGanado SET FechaRegistro = DATEADD(HOUR, 20, CAST(FechaCompra AS datetimeoffset));
UPDATE m SET Fecha = l.FechaRegistro FROM MovimientosDinero m JOIN LotesGanado l ON l.ProyectoId = m.ProyectoId AND l.CostoTotalBs = m.MontoBs WHERE m.Tipo = 'CompraGanado';
UPDATE TrasladosGanado SET FechaRegistro = DATEADD(HOUR, 22, CAST(FechaLlegada AS datetimeoffset));
UPDATE AvancesProductivos SET FechaRegistro = DATEADD(HOUR, 3, FechaMedicion);
UPDATE Incidencias SET FechaReporte = DATEADD(HOUR, 18, CAST(FechaOcurrencia AS datetimeoffset)),
    FechaCierre = CASE WHEN FechaCierre IS NULL THEN NULL ELSE DATEADD(DAY, 4, CAST(FechaOcurrencia AS datetimeoffset)) END;
UPDATE m SET Fecha = i.FechaCierre FROM MovimientosDinero m JOIN Incidencias i ON i.ProyectoId = m.ProyectoId AND i.GastoExtraordinarioBs = m.MontoBs WHERE m.Tipo = 'GastoIncidencia';
UPDATE GastosProyecto SET FechaRegistro = DATEADD(HOUR, 21, CAST(Fecha AS datetimeoffset));
UPDATE m SET Fecha = g.FechaRegistro FROM MovimientosDinero m JOIN GastosProyecto g ON g.ProyectoId = m.ProyectoId AND g.MontoBs = m.MontoBs AND g.Descripcion = m.Descripcion WHERE m.Tipo = 'Gasto';
UPDATE VentasProyecto SET FechaRegistro = DATEADD(HOUR, 20, CAST(Fecha AS datetimeoffset));
UPDATE m SET Fecha = v.FechaRegistro FROM MovimientosDinero m JOIN VentasProyecto v ON v.ProyectoId = m.ProyectoId AND v.NumeroFactura = m.Referencia WHERE m.Tipo = 'Venta';

-- Liquidación cerrada: se calculó, aprobó y pagó en los días siguientes a la última venta. La que sigue en curso no se toca.
DECLARE @l TABLE (Id uniqueidentifier, ProyectoId uniqueidentifier, Base datetimeoffset);
INSERT @l SELECT l.Id, l.ProyectoId, DATEADD(HOUR, 14, CAST((SELECT MAX(v.Fecha) FROM VentasProyecto v WHERE v.ProyectoId = l.ProyectoId) AS datetimeoffset)) FROM Liquidaciones l WHERE l.Estado = 'Pagada';
UPDATE x SET FechaCalculo = DATEADD(DAY, 2, b.Base), FechaAprobacion = DATEADD(DAY, 3, b.Base), FechaLimiteReclamo = DATEADD(DAY, 8, b.Base),
    FechaFirme = DATEADD(DAY, 7, b.Base), FechaPago = DATEADD(DAY, 7, b.Base) FROM Liquidaciones x JOIN @l b ON b.Id = x.Id;
UPDATE x SET FechaConformidad = DATEADD(DAY, 6, b.Base), FechaPago = DATEADD(DAY, 7, b.Base) FROM PagosLiquidacion x JOIN @l b ON b.Id = x.LiquidacionId;
UPDATE m SET Fecha = DATEADD(DAY, 7, b.Base) FROM MovimientosDinero m JOIN @l b ON b.ProyectoId = m.ProyectoId WHERE m.Tipo IN ('ComisionPlataforma','PagoProductor','PagoInversionista');
UPDATE d SET FechaCarga = DATEADD(DAY, -2, d.FechaCarga) FROM Documentos d;
SELECT Nombre, Estado FROM Proyectos ORDER BY Estado;
