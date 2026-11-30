# Datos de demostración

`cargar-demo.mjs` usa la API real para dejar **un proyecto en cada estado**, con sus contratos, facturas, guías GMA, avances, incidencias y liquidaciones. Como pasa por la API, cada regla del negocio se cumple y los archivos quedan cifrados. Después, `fechas-demo.sql` reparte los hechos en los últimos meses.

## Todo con un comando (Linux)

```bash
tools/datos-demo/feria.sh            # levanta base, correo, API y web (carga los datos si faltan)
tools/datos-demo/feria.sh recargar   # borra P11Feria y la carga de cero
tools/datos-demo/feria.sh apagar     # apaga la API y la web
```

Si hay un celular por USB con depuración activa, también lo conecta: se abre `http://localhost:5173` en su Chrome y el modo sin conexión funciona.

## Cargarlos a mano

Conviene una base aparte (`P11Feria`), así tu base `P11` no se toca. Desde la raíz:

```bash
docker compose up -d --wait
cd apps/api && ConnectionStrings__Principal="Server=localhost,1433;Database=P11Feria;User Id=sa;Password=P11.Pruebas-2026;TrustServerCertificate=True" dotnet run --launch-profile https
```

En otra terminal:

```bash
node tools/datos-demo/cargar-demo.mjs
docker cp tools/datos-demo/fechas-demo.sql p11-sqlserver:/tmp/
docker exec p11-sqlserver /opt/mssql-tools18/bin/sqlcmd -C -I -f 65001 -S localhost -U sa -P "P11.Pruebas-2026" -d P11Feria -i /tmp/fechas-demo.sql
```

Si tu `.env` cambia la clave o el puerto, úsalos en las dos cadenas. Para empezar de nuevo se borra la base `P11Feria` y se repite.

## Qué queda

| Proyecto | Estado | Para mostrar |
|---|---|---|
| Engorde Pailón Norte | Liquidado | El ejemplo de la guía: Bs 240.000, utilidad neta Bs 45.600, saldo 0 |
| Tambo San Julián | En liquidación | Diego da su conformidad y cobran los dos |
| Engorde Yapacaní | Vendido | El analista calcula y aprueba |
| Engorde Chiquitania | En ejecución | Avance observado, incidencia abierta, registro sin señal |
| Recría Cuatro Cañadas | En compra y traslado | Registrar la guía GMA e iniciar |
| Engorde Okinawa, Tambo Santa Rosa | En financiamiento | Simular e invertir |
| Engorde Ascensión | Cerrado sin fondos | Devolución de aportes (lo cierra la API sola, en menos de un minuto) |
| Lechería Cotoca | En revisión | Evaluar con visita y checklist |
| Engorde Montero, Cría Roboré | Borrador observado, rechazado | Motivos del analista |

Cuentas (clave `Prueba.p11-2026`): productores `marta.rojas@p11.local` y `jorge.vaca@p11.local`; inversionistas `carla.mendez@p11.local`, `diego.flores@p11.local` y `lucia.camacho@p11.local`. El analista y el administrador son los de la semilla.
