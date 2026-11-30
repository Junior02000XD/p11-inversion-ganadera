# Tareas del equipo para cerrar el Sprint 3

**Plazo: martes 01/12, 20:00**, para que Julio una los aportes y arme el ZIP antes del miércoles 7:00. Son cosas que hoy faltan de verdad. Cada tarea toca archivos distintos.

## Antes de empezar

```bash
git fetch
git switch sprint-3 && git pull
git switch -c aporte-s3/tu-nombre      # p. ej. aporte-s3/sergio
dotnet test tests/api                  # 159 en verde antes de tocar nada; no necesita Docker
```

Commits con **tu** usuario y correo de GitHub, en español, uno por tarea. Al terminar: `git push -u origin aporte-s3/tu-nombre` y un pull request **hacia `sprint-3`** (no hacia `main`).

Para ver la app funcionando: [instalación](../../../README.md#instalación-en-una-máquina-nueva) y [datos de demostración](../../../tools/datos-demo/README.md).

Quien use ayuda de IA tiene que poder explicar cada línea: la defensa es individual.

## Sergio

1. **Pruebas de cuentas** (archivo nuevo `tests/api/Integration/CuentasTests.cs`). Copia el estilo de `LiquidacionTests.cs`; `PasosCiclo.EnEjecucion`, `Gastar`, `Vender` y `Saldo` ya arman el escenario. Un `[Fact]` por caso:

   | Caso | Esperado |
   |---|---|
   | Gasto mayor que el saldo | 409 |
   | Gasto o venta sin comprobante | 400 |
   | Vender más cabezas de las que hay | 400 |
   | Anular un gasto | 200 y el saldo vuelve al valor anterior |
   | Anular dos veces lo mismo | 409 |
   | Anular una venta cuyo dinero ya se gastó | 409 |

2. **Clases, objetos y DER contra la base.** Comparar los diagramas con las tablas reales (`SELECT TABLE_NAME, COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS`). Anotar las diferencias en el pull request, o «sin diferencias».
3. **Verifica y defiende:** ficha del proyecto, validación, evaluación y publicación (RF-05, RF-07 a RF-10), y qué entidades son tabla o se calculan.

## Matías

1. **Pruebas de los estados de operación y cierre** (archivo nuevo `tests/api/Patterns/EstadosCicloTests.cs`). `StateTests.cs` solo cubre hasta «En financiamiento». Para cada estado desde «En compra y traslado»: la transición que admite y una que no (`TransicionInvalidaException`). Sin base de datos.
2. **Prueba de usabilidad (RNF-05).** Cinco personas sin experiencia ganadera invierten Bs 2.000 sin ayuda, con las cuentas de prueba. Se anota si lo lograron, cuánto tardaron y dónde se trabaron. El criterio: 4 de 5 en menos de 10 minutos. Resultado en `docs/06_Gestion/Sprint_3/Prueba_de_Usabilidad.md`, **sin nombres** (Persona 1 a 5) y con lo que pase, aunque no se cumpla.
3. **Firefox (RNF-08).** Recorrer login, catálogo, inversión y portafolio. Anotar versión y problemas en el mismo archivo.
4. **Verifica y defiende:** catálogo, simulador, advertencias y cierre de ronda (RF-11, RF-12, RF-17, RNF-06), y el diagrama de estados.

## Brandon

1. **Respuestas en Swagger.** Los siete controladores nuevos (`Avances`, `Compras`, `Cuentas`, `Expedientes`, `Incidencias`, `Liquidaciones`, `Rondas`) no declaran 401 ni 403, y a la mayoría le falta 404. Agregarlas como en `ProyectosController`, donde correspondan, y comprobarlo en `/swagger`.
2. **Pruebas de avances** (archivo nuevo `tests/api/Integration/AvancesTests.cs`): lechería con un cambio de litros mayor al 30 % queda observado; cabezas que no coinciden, observado; fecha anterior al último control, observado; el analista valida y descarta; un inversionista no puede registrar (403).
3. **Cámara y GPS reales (RF-18).** En un Android por USB (`adb reverse tcp:5173 tcp:5173` y la web con `npm run demo`): registrar un avance con una foto de la cámara y la ubicación del teléfono. Anotar modelo, versión y resultado en el pull request. **La captura no debe mostrar tu ubicación real.**
4. **Verifica y defiende:** inversión, contrato, pago, avances e incidencias (RF-13 a RF-16, RF-18 a RF-20, RNF-04), y los diagramas de secuencia.

## Julio

Une los pull requests, actualiza Excel, documentos y ZIP. **Verifica y defiende:** cuentas y seguridad (RF-01 a RF-04, RF-06, RNF-01, RNF-02, RNF-07), expediente, liquidación, pagos y portafolio (RF-22 a RF-26).

## Cómo se verifica un módulo

Con los datos de demostración, recorrer cada requerimiento de tu lista en la web: el camino correcto y uno que tiene que fallar (la columna «Parámetro de aceptación» del Excel dice cuál). Avisar a Julio la fecha y lo que encontraste; se anota en «Verificado el» de la hoja «Seguimiento». Para estudiar: secciones 2, 3 y 9 de la [guía](../../07_Guias/guia-de-estudio.html).
