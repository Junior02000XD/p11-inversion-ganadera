# Sprint 3 — Flujo completo (04/12/2026)

**Alcance:** todo el ciclo después de la inversión: cierre de ronda, compra y traslado, avances (también sin señal), incidencias y seguro, expediente, liquidación, reclamos, pago y portafolio. Desde este sprint la plataforma se llama **Bovium**.

La explicación completa está en la [guía de estudio](../../07_Guias/guia-de-estudio.html): el negocio (sección 2), las entidades (sección 3) y cada pantalla (sección 9).

## Requerimientos → implementación → prueba

| Req. | Criterio de aceptación (ERS) | API | Pantalla web | Prueba |
|---|---|---|---|---|
| RF-17 | Sin financiamiento mínimo se devuelven todos los aportes y se notifica. | GET /api/rondas; POST /api/rondas/{id}/cerrar; cierre automático | /rondas, /rondas/:id | RondasTests |
| RF-18 | El registro queda en el expediente con foto, fecha y coordenadas. | POST /api/avances/{proyectoId} | /avance, /avance/pendientes | OperacionTests |
| RF-19 | Un dato fuera de rango se marca y pasa al analista. | POST /api/avances/{id}/revision | /avance (analista) | OperacionTests |
| RF-20 | La incidencia aparece en el expediente y los inversionistas reciben aviso. | POST /api/incidencias/{proyectoId}; /resolucion | /incidencias | OperacionTests |
| RF-21 | Cada incidencia muestra su reclamo y su estado. | POST /api/incidencias/{id}/reclamo; /reclamo/respuesta | /reclamos | OperacionTests |
| RF-22 | El inversionista ve todos los eventos en orden con sus documentos. | GET /api/expedientes/{proyectoId} | /expedientes/:id | LiquidacionTests, BuilderTests |
| RF-23 | Se muestra cada componente y el monto de cada participación. | POST /api/cuentas/{id}/ventas, /gastos; POST /api/liquidaciones/{id}/calcular | /liquidacion | LiquidacionTests, CompositeTests, StrategyTests |
| RF-24 | Sin aprobación no se paga; un reclamo vuelve al analista con la evidencia. | POST /api/liquidaciones/{id}/aprobar; /pagos/{id}/reclamo | /liquidacion | LiquidacionTests |
| RF-25 | Exitosa: constancia. Fallida: aviso y nuevo intento con datos corregidos. | POST /api/liquidaciones/pagos/{id}/conformidad | /liquidacion | LiquidacionTests |
| RF-26 | El portafolio coincide con las constancias emitidas. | GET /api/portafolio | /portafolio | LiquidacionTests, InversionesTests |
| RNF-03 | Bitácora inmodificable. | HistorialProyecto, HistorialVerificacion; el dinero se anula, no se borra | /admin/bitacora | InmodificablesTests, CommandTests |
| RNF-04 | Un registro sin señal se sube al reconectar, sin pérdidas ni duplicados. | Cola en el celular; el mismo id no se duplica | /avance/pendientes | OperacionTests y prueba en modo avión |
| RNF-09 | Aportes, devoluciones y liquidaciones cuadran. | GET /api/expedientes/{id}/conciliacion; saldo 0 al liquidar | /expedientes/:id (Dinero) | LiquidacionTests, RondasTests |
| RNF-11 | Cada compra o traslado tiene su GMA. | POST /api/compras/lotes/{id}/traslados exige GMA vigente | /compra, /traslado | OperacionTests |

Resultado: `dotnet test tests/api` → **159 pruebas, 0 fallas**. `npm run build` sin errores.

## Reglas internas del negocio

La ERS deja el reparto y la comisión por acordar con el cliente. Estas reglas las fijó el equipo para que el sistema sea coherente. No agregan requerimientos.

- **Reparto.** El productor propone su parte de la utilidad en la ficha (0 a 60 %) y queda fija al publicar.
- **Comisión de éxito** del 5 % de la utilidad bruta, solo si hay ganancia (`appsettings.json` → `ReglasNegocio`).
- **Dos mínimos**: por persona (`InversionMinimaBs`) y de la ronda (`FinanciamientoMinimoBs`).
- **Participación** provisional al pagar (sobre la meta) y definitiva al cerrar la ronda (sobre lo recaudado).
- **Cuenta**: utilidad bruta = ingresos (ventas + indemnizaciones) − costos (compra + gastos) − pérdidas (gasto extra de incidencias validadas). Un animal muerto no se resta otra vez: ya no está en la venta.
- **Existencias**: todo animal recibido termina vivo, perdido o vendido.
- **Dinero**: no se gasta más que el saldo; nada se edita ni se borra; en un proyecto liquidado el saldo es 0.
- **Liquidación**: Calculada → Aprobada (OTP) → (En reclamo) → Firme → Pagada. Cinco días para reclamar.
- **Supuesto** que no se valida: un productor tiene un solo predio.

El simulador usa la misma regla de reparto que la liquidación.

## Qué se guarda y qué se calcula

Cada clase del diagrama lleva «tabla» o «calculada». El [DER](../../03_Diagramas/10_DER/) tiene solo las tablas reales. Se calculan, sin tabla: `CalculoLiquidacion`, `VistaExpediente`, `ConfiguracionEscenario`, `CupoProyecto`, `ExistenciasGanado` y el saldo.

## Cambios de nombre

Los nombres que terminaban en «-En» o parecían una oración cortada se cambiaron en código, base y JSON: `CreadaEn` → `FechaCreacion`, `ReservadaHasta` → `FechaLimiteReserva`, `MontoMinimoBs` → `InversionMinimaBs`, `ContratoInversion` → `PlantillaContrato`, entre otros. La migración `NombresDescriptivos` solo renombra columnas: no se pierden datos. `Sprint3Operacion` crea las tablas nuevas. Las dos se aplican solas al arrancar la API.

Siguen con el nombre provisional los identificadores técnicos: namespaces `P11.*`, base `P11`, cuentas `@p11.local`, contenedores y repositorio.

## Sin conexión (RNF-04)

La web es instalable (PWA): un *service worker* la abre sin red y los avances esperan en IndexedDB. Cada avance lleva un id creado en el celular, y la API no lo guarda dos veces. Funciona con `npm run demo` (versión compilada); en `npm run dev` el *service worker* no se registra. En un celular hace falta HTTPS, o USB con `adb reverse tcp:5173 tcp:5173`. La app en Java queda pendiente.

## Guion de la demo (≈ 8 min)

Con los [datos de demostración](../../../tools/datos-demo/README.md) y `npm run demo`:

1. **Inversionista** (`carla.mendez@p11.local`): catálogo, simulador e inversión completa.
2. **Administrador**: «Cerrar ronda», la financiada y la que cerró sin fondos.
3. **Analista**: en «Recría Cuatro Cañadas», guía GMA vencida (409) y vigente. Iniciar la ejecución.
4. **Productor** (`marta.rojas@p11.local`) sin conexión: registrar un avance, verlo pendiente y reconectar.
5. **Analista**: avance observado e incidencia de «Engorde Chiquitania».
6. **Analista**: calcular y aprobar la liquidación de «Engorde Yapacaní».
7. **Inversionista** (`diego.flores@p11.local`): en «Tambo San Julián», dar conformidad y cobrar. Con una cuenta que termina en `0000` la transferencia falla y se corrige.
8. Expediente de «Engorde Pailón Norte»: la historia y el saldo en 0.

## Entrega

[`../../08_Entregas/Proyecto_de_Sistemas/Entrega_Sprint_3.pdf`](../../08_Entregas/Proyecto_de_Sistemas/Entrega_Sprint_3.pdf), con la estructura del Sprint 2 más el flujo completo. Se ajusta cuando llegue la consigna.

## Capturas

34 a 50 en [`../../07_Guias/capturas/`](../../07_Guias/capturas/).

## Falta verificar fuera del código

- **RNF-05**: prueba con 5 usuarios sin experiencia.
- **RNF-08**: Firefox.
- **RNF-10**: repetir con red 4G real y la API publicada.

## Pruebas en un teléfono (30/11/2026)

Infinix X6885, Android 16, Chrome 158, conectado por USB (`adb reverse`).

| Prueba | Resultado |
|---|---|
| Login, catálogo, simulador, portafolio, expedientes, liquidación y rondas | Cargan sin desborde horizontal |
| Inversión completa: reservar, firmar con OTP, pagar y constancia | Correcta |
| Sin conexión con el servidor (RNF-04) | La app abre, el avance queda pendiente y se envía al reconectar, una sola vez |
| Foto de 7,6 MB | Se rechazaba por superar 5 MB. Corregido: se achica en el celular antes de guardarla (`src/fotos.js`) |
| Instalable | Cumple los criterios de Chrome |
| Carga de portafolio y expediente, 20 veces cada uno, 4G simulado (9 Mbps) sin caché | p95 de 1,1 s |
| Igual, con 4G lento simulado (1,6 Mbps) | p95 de 1,7 s |

El GPS se simuló con una ubicación fija y las fotos se generaron en la página: falta probar la cámara y el GPS reales.
