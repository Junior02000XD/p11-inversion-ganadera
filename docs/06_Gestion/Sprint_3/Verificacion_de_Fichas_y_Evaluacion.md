# Verificación de fichas y evaluación

**Fecha:** 30/11/2026, entre 19:37 y 19:44 (Bolivia, UTC−4). Aporte de Sergio para el cierre del Sprint 3.

## Entorno y alcance

- Rama de partida: `sprint-3`, commit `e297349a01fa76a2bd315782d0f44df7fb240029`.
- Windows; Microsoft Edge **158.0.4370.45**; web en `http://127.0.0.1:5173`, API real en `http://localhost:5080` y SQL Server 2022 en la base independiente `BoviumSergioSprint3`.
- Datos de demostración cargados mediante `tools/datos-demo/cargar-demo.mjs`; correos locales capturados con Mailpit, sin envíos externos. La comparación de modelos está en [Comparacion_de_Modelos.md](Comparacion_de_Modelos.md).
- Criterios tomados de `Gestion_de_Sprints.xlsx`, hoja **Requerimientos**, filas **48 y 50 a 53**, columna **R** («Parámetro de aceptación»). El Excel se consultó sin modificarlo.
- Se recorrieron las pantallas con las cuentas locales de productor, Marta, analista e inversionista. Las decisiones se probaron con datos ficticios. El escenario de rechazo se preparó por la API real y se decidió desde la web.

## RF-05: documentos del productor y predio

**Camino que debe fallar:** crear «Tambo Verificación Sergio» con `productor@p11.local` y pulsar «Enviar a evaluación técnica», sin documentos del predio aprobados. La web mostró: «Faltan documentos aprobados: el RUNSA y el título de propiedad o el contrato de alquiler». El proyecto permaneció **Borrador**.

**Camino correcto:** con Marta, «Documentos del predio» mostró RUNSA y título **Aprobado**. Se creó «Engorde Verificación Sergio» y se envió desde la web: quedó **En revisión técnica** y apareció en la cola del analista. Resultado: **conforme**.

## RF-07: ficha por línea productiva

Se alternó entre Engorde y Lechería. Engorde mostró cabezas, peso inicial/meta y costos; Lechería mostró vacas en ordeño, litros/día y precio/litro, sin los campos de engorde.

Se guardaron dos fichas válidas como **Borrador**: «Tambo Verificación Sergio» (10 vacas, 150 litros/día, Bs 4,20/litro) y «Engorde Verificación Sergio» (10 cabezas, 200 → 420 kg, Bs 20.000 de costos). Ambas con Bs 60.000 requeridos, Bs 100 de inversión mínima, Bs 60.000 para arrancar, 30 % del productor y 8 meses. La ficha vacía fue rechazada y no creó proyecto. Resultado: **conforme**.

## RF-08: obligatorios y rangos

**Camino que debe fallar:** guardar el formulario vacío marcó errores junto al nombre, ubicación, animales, pesos, costos, montos y plazo. Con una ficha completa pero participación del productor **61 %**, marcó el rango **0 a 60 %** y no guardó.

**Camino correcto:** corregir la participación a **30 %** permitió guardar y, con los documentos aprobados, enviar a revisión. Resultado: **conforme**. Observación menor de texto: el resumen «Completa los campos obligatorios» también aparece para un error de rango; el mensaje del campo sí explica el límite correcto.

## RF-09: evaluación, observación y rechazo

- «Observar» y «Rechazar» sin motivo fueron rechazados con «Escribe las observaciones o el motivo para el productor».
- El analista observó «Engorde Verificación Sergio» con «Prueba Sergio: detallar alimentación y sanidad antes de publicar». La web confirmó la devolución. Desde la cuenta de Marta se comprobó **Borrador**, con ese texto visible. Se reenvió a revisión y el historial conservó ambas acciones.
- En «Engorde Rechazo Sergio», el analista registró el motivo «Prueba Sergio: capacidad de alimentación insuficiente para el proyecto». Desde la cuenta de Marta se comprobó **Rechazado**, con el mismo motivo visible. No apareció en el catálogo del inversionista.
- «Aprobar y publicar» sin fecha de visita fue rechazado: «No se aprueba sin la visita técnica: indica la fecha».

Resultado: **conforme**. La visita del 30/11 y los cinco puntos del checklist usados después son datos de prueba, no una visita de campo efectuada por Sergio.

## RF-10: publicación con riesgos y tres escenarios

Con fecha y los cinco puntos de visita completos, la web rechazó publicar sin riesgos. Al agregar riesgo **Medio** y una descripción, volvió a rechazar por faltar los supuestos de los tres escenarios.

Se ingresaron rendimiento **22 %**, costos **8 %**, mortalidad **2 %**, variación **8 %** y los riesgos «Prueba: variación del precio de venta, sequía y mortalidad». La web confirmó que «Engorde Verificación Sergio» quedó publicado. El productor lo vio **En financiamiento**.

Desde la cuenta del inversionista se comprobó su presencia en el catálogo y la descripción de riesgos. Para Bs 1.000 se mostraron **Pesimista**, **Esperado** y **Optimista**, con valores finales Bs **1.026,60**, **1.079,80** y **1.133**, y la advertencia de estimación sin garantía. Resultado: **conforme**.

## Pruebas de cuentas

Archivo nuevo: `tests/api/Integration/CuentasTests.cs`, seis `[Fact]` con el estilo de `LiquidacionTests` y los escenarios reales de `PasosCiclo`.

| Caso | Resultado verificado |
|---|---|
| Gasto mayor que el saldo | 409; saldo intacto y ningún gasto registrado. |
| Gasto o venta sin comprobante | 400 en ambos; error en `Comprobante`/`Factura`; sin registros ni cambio de saldo. |
| Vender 11 de las 10 cabezas recibidas | 400; sin venta ni cambio de saldo. |
| Anular gasto de Bs 12.000 | 200; saldo anterior restituido; registro, comprobante y motivo conservados. |
| Anular por segunda vez el gasto | 409; sin doble reintegro ni reemplazo del motivo original. |
| Anular venta cuyo dinero ya se gastó | Venta 10.000, gasto 55.000 tras un saldo inicial 50.000: quedan 5.000; anulación 409; venta vigente y saldo intacto. |

Comprobación inicial: **159/159**. Tras agregar los casos: **165/165**, cero fallos y cero omitidas, con `dotnet test tests/api`. Las pruebas de integración usan EF en memoria; la comprobación web y de esquema anterior usa SQL Server real. Los nuevos casos no cambian código de producción.

## Para la defensa individual

1. **RF-05:** identidad verificada y documentos del predio aprobados son requisitos distintos. RUNSA más título **o** alquiler habilitan el envío; `RequisitosEnvio` encadena las validaciones.
2. **RF-07/RF-08:** Factory Method selecciona `ProyectoEngorde` o `ProyectoLecheria`; cada clase valida sus campos. Los errores de la API se asocian al campo de la ficha. Un borrador guardado no está publicado.
3. **RF-09:** el analista decide; observar devuelve a borrador, rechazar conserva el motivo, aprobar exige visita/checklist. `EvaluacionesTecnicas` guarda la evaluación y `HistorialProyectos` la transición y su responsable.
4. **RF-10:** solo desde revisión se publica con riesgos y supuestos completos. Se guardan en `Proyectos`, se congela la comisión y se crea `RondasFinanciamiento`. Los tres resultados de simulación se calculan; no hay tres tablas de escenarios.
5. **Clases y tablas:** explicar `Usuario → AspNetUsers`, roles mediante dos tablas, herencia de proyectos en una tabla con discriminador, saldo desde movimientos y `PagoLiquidacion.MontoBs = CapitalBs + UtilidadBs`. Usar la comparación de modelos para distinguir las omisiones del DER de errores en la base.
6. **Cuentas:** un 409 indica conflicto con el saldo o el estado del registro; un 400 indica datos inválidos o archivos ausentes. Anular agrega el movimiento contrario y conserva evidencia. Cada prueba crea su propio proyecto financiado, comprado y trasladado antes de medir el resultado.

## Aviso para Julio y seguimiento

**Verificado el: 30/11/2026** para RF-05, RF-07, RF-08, RF-09 y RF-10. Registrar esta fecha en **Seguimiento**, columna **M**, filas **9, 11, 19, 20 y 21** al integrar el aporte.

Se encontraron los resultados funcionales esperados en los recorridos descritos; queda una mejora menor de texto en RF-08 y las omisiones documentales del DER detalladas en la comparación. Este informe y el PR dejan el aviso y la evidencia para Julio. La defensa oral sigue siendo individual: Sergio debe repasar el código y explicar los casos; este documento es un guion de estudio.
