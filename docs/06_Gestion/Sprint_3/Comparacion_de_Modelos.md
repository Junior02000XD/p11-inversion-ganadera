# Comparación de Clases, Objetos y DER con SQL Server

Verificado el **30/11/2026**, por el aporte de Sergio, sobre `sprint-3` en el commit base `e297349a01fa76a2bd315782d0f44df7fb240029`.

## Base consultada y evidencia

SQL Server **16.0.1000.6** (2022), base local independiente `BoviumSergioSprint3`, creada por la API con las cuatro migraciones del repositorio, hasta `20261130170557_Sprint3Operacion`. Se cargaron los datos de `tools/datos-demo/cargar-demo.mjs` mediante la API real. No se usó la base en memoria de las pruebas para esta comparación.

Se consultó `INFORMATION_SCHEMA.COLUMNS` y se contrastaron las claves con `sys.foreign_key_columns`. Resultado físico: **27 tablas, 284 columnas y 36 claves foráneas**. Las consultas y su resultado completo están en:

- [Consultar_Modelos.sql](Evidencias_Modelos/Consultar_Modelos.sql), de solo lectura.
- [Resultado_SQL.txt](Evidencias_Modelos/Resultado_SQL.txt), captura de la ejecución del 30/11/2026.

Para repetir, aplicar las migraciones a una base de prueba, cargar la demostración y ejecutar el SQL con SSMS o `sqlcmd -S localhost -E -C -d <base-de-prueba> -f 65001 -W -s "|" -i docs/06_Gestion/Sprint_3/Evidencias_Modelos/Consultar_Modelos.sql`.

## DER: diferencias encontradas

Se revisaron los cuatro editables de `docs/03_Diagramas/10_DER/`: el esquema general y las tres láminas detalladas.

| Comparación | Resultado |
|---|---|
| Tablas dibujadas | Las 22 existen en SQL Server. |
| Columnas representadas en las láminas detalladas | Todas existen y coinciden en tipo SQL y nulabilidad. |
| Tablas técnicas omitidas | `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens` y `__EFMigrationsHistory`. Son cinco tablas adicionales a las 22 representadas. |
| Columnas omitidas en `AspNetUsers` | `UserName`, `NormalizedUserName`, `NormalizedEmail`, `PhoneNumberConfirmed`, `SecurityStamp`, `ConcurrencyStamp`, `LockoutEnabled`, `TwoFactorEnabled`. |
| Columnas omitidas en `AspNetRoles` | `NormalizedName`, `ConcurrencyStamp`. |
| Relaciones del esquema general `00-todas-las-tablas.mmd` | Representa 32 de las 36 FK reales; omite las cuatro de las tablas auxiliares de Identity anteriores. |
| Relaciones de las tres láminas detalladas | Representan 30 FK. Además de las cuatro de Identity, omiten `GastosProyecto.ComprobanteId → Documentos.Id` y `VentasProyecto.FacturaId → Documentos.Id`. Estas dos sí están en el esquema general. |

Por tanto, el DER es una representación parcial del esquema físico; no corresponde informar «sin diferencias» para todo el DER. Las omisiones técnicas no requieren crear tablas del negocio. Conviene completar las dos relaciones de comprobantes en la lámina de cierre y aclarar el alcance de las tablas de Identity en la próxima regeneración de los diagramas. Este aporte registra las diferencias sin modificar los editables ni sus exportaciones.

## Clases: correspondencia y entidades calculadas

Se contrastaron los atributos de las clases marcadas «tabla» en `Clases.mdj` con las columnas reales, excluyendo los atributos marcados como derivados y teniendo en cuenta las asociaciones. **No se encontraron atributos persistentes dibujados sin su columna equivalente**, con estas correspondencias necesarias para interpretar el diagrama:

| Clase o concepto | Persistencia real |
|---|---|
| `Usuario` | `AspNetUsers`; `correo` es `Email`, `celular` es `PhoneNumber`. `roles` se representa mediante `AspNetUserRoles` y `AspNetRoles`, no mediante una columna `Roles`. |
| `ProyectoGanadero`, `ProyectoEngorde`, `ProyectoLecheria` | Una sola tabla `Proyectos` (TPH). `LineaProductiva` es el discriminador; los campos de engorde y lechería comparten tabla. Las subclases marcadas «tabla» no son dos tablas adicionales. |
| `DocumentoArchivo`, `Inversion`, `RondaFinanciamiento`, `EvaluacionTecnica` | `Documentos`, `Inversiones`, `RondasFinanciamiento`, `EvaluacionesTecnicas`. Las FK se muestran como asociaciones. |
| Operación y cuentas | `LotesGanado`, `TrasladosGanado`, `AvancesProductivos`, `Incidencias`, `ReclamosSeguro`, `GastosProyecto`, `VentasProyecto`, `MovimientosDinero`. |
| Cierre e historial | `Liquidaciones`, `PagosLiquidacion`, `ReclamosLiquidacion`, `HistorialProyectos`, `HistorialVerificaciones`, `CodigosOtp`. |
| `CupoProyecto`, `ConfiguracionEscenario`, `DatosPublicacion`, `PlantillaContrato`, `VistaExpediente` | Objetos calculados o de intercambio; no son tablas. Los supuestos se guardan en `Proyectos`; el texto y versión del contrato firmado se conservan en `Inversiones`. |
| `ExistenciasGanado`, `CalculoLiquidacion`, `ConceptoLiquidacion` | Se arman a partir de los hechos registrados. La liquidación aprobable sí tiene una versión persistida en `Liquidaciones`. |
| Saldo del proyecto | Se suma desde `MovimientosDinero`; no existe una tabla o columna `Saldo` del proyecto. |
| `PagoLiquidacion.MontoBs` | `CapitalBs + UtilidadBs`; no es columna. `AppDbContext` lo excluye expresamente. |
| `ProyectoGanadero.Linea` y `EstadoActual` | Se obtienen del tipo concreto y de `Estado`; `AppDbContext` los excluye. Los estados, fábricas y servicios de patrones tampoco son tablas. |

`DateTime` y `UUID` del UML son tipos lógicos: en SQL se usan, según el campo, `datetimeoffset`/`date` y `uniqueidentifier`. Esta comparación de Clases verifica correspondencia de persistencia; no afirma que el UML enumere todas las columnas auxiliares de Identity.

## Objetos: comparación con la demostración

Se revisó `Objetos.mdj` y su PNG. Los siete objetos representan el caso de **Engorde Pailón Norte** y una inversión de ejemplo, la de Diego. Se consultaron las filas vinculadas por las FK reales.

| Objeto | Valores comprobados en SQL | Resultado |
|---|---|---|
| `diego:Usuario` | Diego Flores Rocha, Inversionista, Verificado | Coincide. |
| `marta:Usuario` | Marta Rojas Peña, Productor, Verificado | Coincide en la base de demostración y sus roles. |
| `inversion01:Inversion` | Bs 2.400; Liquidada; 1 %; participación definitiva; contrato `2.0 (2026-12)` | Coincide. |
| `pailonNorte:ProyectoEngorde` | Bs 240.000; productor 30 %; comisión 5 %; Liquidado | Coincide. |
| `ronda01:RondaFinanciamiento` | Financiada; Bs 240.000 recaudados | Coincide. |
| `liquidacion01:Liquidacion` | Versión 1; ingresos 290.000; costos 240.000; pérdidas 2.000; comisión 2.400; utilidad neta 45.600; productor 13.680 | Coincide. |
| `pago01:PagoLiquidacion` | Capital 2.400; utilidad 319,20; total calculado 2.719,20; Pagado | Coincide. |

**Objetos: sin diferencias en los valores representados.** Es una muestra de una de las tres inversiones del proyecto, no el conjunto de filas de la base. Los puntos y comas del dibujo son formato boliviano; SQL devuelve los números con punto decimal.
