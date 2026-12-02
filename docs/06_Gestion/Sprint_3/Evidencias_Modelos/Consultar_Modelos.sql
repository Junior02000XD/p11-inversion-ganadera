-- Ejecutar sobre una base de demostración creada por las migraciones de sprint-3.
-- Consultas de solo lectura para contrastar Clases, Objetos y DER.
SET NOCOUNT ON;

SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
ORDER BY TABLE_NAME, ORDINAL_POSITION;

SELECT t.name AS Tabla, c.name AS Columna,
       tr.name AS TablaReferenciada, cr.name AS ColumnaReferenciada
FROM sys.foreign_key_columns f
JOIN sys.tables t ON f.parent_object_id = t.object_id
JOIN sys.columns c ON f.parent_object_id = c.object_id AND f.parent_column_id = c.column_id
JOIN sys.tables tr ON f.referenced_object_id = tr.object_id
JOIN sys.columns cr ON f.referenced_object_id = cr.object_id AND f.referenced_column_id = cr.column_id
ORDER BY t.name, c.name;

SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId;

-- Los siete objetos de Objetos.mdj pertenecen al ejemplo de Pailón Norte.
SELECT p.Nombre, p.LineaProductiva, p.MontoRequeridoBs, p.ParticipacionProductorPct,
       p.ComisionPct, p.Estado, u.NombreCompleto AS Productor, u.EstadoVerificacion
FROM Proyectos p JOIN AspNetUsers u ON u.Id = p.ProductorId
WHERE p.Nombre = N'Engorde Pailón Norte';

SELECT u.NombreCompleto, u.EstadoVerificacion, r.Name AS Rol,
       i.MontoBs, i.Estado, i.ParticipacionPct, i.ParticipacionDefinitiva, i.VersionContrato
FROM Inversiones i
JOIN Proyectos p ON p.Id = i.ProyectoId
JOIN AspNetUsers u ON u.Id = i.InversionistaId
JOIN AspNetUserRoles ur ON ur.UserId = u.Id
JOIN AspNetRoles r ON r.Id = ur.RoleId
WHERE p.Nombre = N'Engorde Pailón Norte' AND u.Email = 'diego.flores@p11.local';

SELECT r.Estado, r.MontoRecaudadoBs
FROM RondasFinanciamiento r JOIN Proyectos p ON p.Id = r.ProyectoId
WHERE p.Nombre = N'Engorde Pailón Norte';

SELECT l.Version, l.IngresosBs, l.CostosBs, l.PerdidasBs, l.ComisionBs,
       l.UtilidadNetaBs, l.ParteProductorBs
FROM Liquidaciones l JOIN Proyectos p ON p.Id = l.ProyectoId
WHERE p.Nombre = N'Engorde Pailón Norte';

-- MontoBs se calcula: no existe esa columna en PagosLiquidacion.
SELECT pago.CapitalBs, pago.UtilidadBs, pago.CapitalBs + pago.UtilidadBs AS MontoBs, pago.Estado
FROM PagosLiquidacion pago
JOIN Inversiones i ON i.Id = pago.InversionId
JOIN Proyectos p ON p.Id = i.ProyectoId
JOIN AspNetUsers u ON u.Id = i.InversionistaId
WHERE p.Nombre = N'Engorde Pailón Norte' AND u.Email = 'diego.flores@p11.local';
