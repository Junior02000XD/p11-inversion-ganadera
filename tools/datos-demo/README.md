# Datos de demostración

`cargar-demo.mjs` usa la API real para dejar **al menos tres proyectos en cada etapa**, con sus contratos, facturas, guías GMA, avances, incidencias y liquidaciones. Así cada flujo se puede mostrar una vez en el ensayo, otra en la presentación y queda una copia de repuesto. Como todo pasa por la API, cada regla del negocio se cumple y los archivos quedan cifrados. Después, `fechas-demo.sql` reparte los hechos en los últimos meses según la etapa de cada proyecto.

## Todo con un comando (Linux)

```bash
tools/datos-demo/feria.sh            # levanta base, correo, API y web (carga los datos si faltan)
tools/datos-demo/feria.sh recargar   # borra P11Feria y la carga de cero (unos 55 s)
tools/datos-demo/feria.sh apagar     # apaga la API y la web
```

La API corre en `http://localhost:5080`, con el perfil `http`. La usan la web (por el proxy de `vite preview`, en el 5173) y la app Android. Si hay un celular por USB con depuración activa, el script hace `adb reverse` de los dos puertos: en el celular funcionan la app Bovium y `http://localhost:5173` en Chrome, con el modo sin conexión.

Correos (códigos OTP y avisos): `http://localhost:8025`. Swagger: `http://localhost:5080/swagger`.

## Una ventana por rol

```bash
tools/datos-demo/ventanas.sh          # productor, analista, inversionista, inversionista2, admin y correo
tools/datos-demo/ventanas.sh cerrar   # cierra solo esas ventanas
```

Cada rol abre Brave con un perfil propio, en `~/.cache/bovium-defensa/`. Hace falta porque la web guarda el usuario en `localStorage`, que comparten todas las pestañas de un mismo perfil. Cada rol se ve distinto, para que se sepa qué rol está en pantalla: productor Pampa claro, analista Cuero claro, inversionistas Pampa oscuro y administrador Cuero oscuro. Al cerrar una ventana se pierde la sesión, porque el token vive en `sessionStorage`.

## Cargarlos a mano

Conviene una base aparte (`P11Feria`), así tu base `P11` no se toca. Desde la raíz:

```bash
docker compose up -d --wait
cd apps/api && ConnectionStrings__Principal="Server=localhost,1433;Database=P11Feria;User Id=sa;Password=P11.Pruebas-2026;TrustServerCertificate=True" dotnet run --launch-profile http
```

En otra terminal:

```bash
node tools/datos-demo/cargar-demo.mjs        # usa http://localhost:5080; otra dirección: API_URL=...
docker cp tools/datos-demo/fechas-demo.sql p11-sqlserver:/tmp/
docker exec p11-sqlserver /opt/mssql-tools18/bin/sqlcmd -C -I -f 65001 -S localhost -U sa -P "P11.Pruebas-2026" -d P11Feria -i /tmp/fechas-demo.sql
```

Si tu `.env` cambia la clave o el puerto, úsalos en las dos cadenas. Para empezar de nuevo se borra la base `P11Feria` y se repite.

## Archivos para subir en vivo

El script deja en `tools/datos-demo/archivos/` (ignorada por git) los archivos que piden las pantallas. Para generarlos sin tocar la base: `node tools/datos-demo/cargar-demo.mjs --solo-archivos`.

| Archivo | Dónde se usa |
|---|---|
| `01-ci-frente.png`, `02-ci-dorso.png`, `03-selfie.png` | Verificar identidad |
| `04-selfie-revision.png` | Verificar identidad: va a revisión manual del analista (el nombre tiene «revision») |
| `05-runsa.pdf`, `06-titulo-propiedad.pdf` | Documentos del predio |
| `07-factura-compra.pdf`, `08-guia-gma.pdf` | Compra y traslado |
| `09-foto-avance.png` | Avance productivo |
| `10-evidencia-incidencia.png`, `11-certificado-veterinario.pdf` | Incidencias |
| `12-comprobante-gasto.pdf`, `13-factura-venta.pdf` | Gastos y ventas de la liquidación |

## Cuentas

Clave de todas: **`Vaca.1234`**, todas `@p11.local`, incluidos el analista (`analista@p11.local`) y el administrador (`admin@p11.local`). La clave es fácil, pero cumple la regla de la API (8 caracteres, mayúscula, minúscula, número y símbolo), así que nada contradice el RNF-01. `feria.sh` se la pone también a las cuentas de la semilla, solo en `P11Feria`. Si cargás a mano, la semilla usa las claves de `appsettings.Development.json`.

| Para qué | Cuentas |
|---|---|
| Productores verificados | `marta.rojas` (la del celular: tiene los tres engordes en ejecución), `jorge.vaca`, `rosa.antelo`, `pedro.justiniano` |
| Inversionistas verificados | `carla.mendez`, `diego.flores`, `lucia.camacho`, `andres.salvatierra`, `valeria.paz`, `fernando.ribera` |
| Identidad en revisión manual | `sofia.vargas`, `luis.chavez` (productor), `ana.coimbra` |
| RUNSA y título pendientes | `hugo.montano`, `elena.soliz` |
| Mostrar el bloqueo al 5.º intento | `bloqueo1`, `bloqueo2`, `bloqueo3` |
| Inversionista sin verificar | `raul.pena` |

## Proyectos

| Etapa | Proyectos | Para mostrar |
|---|---|---|
| Liquidado | Engorde Pailón Norte, Engorde Mineros | Pailón Norte es el ejemplo de la guía: Bs 240.000, utilidad neta Bs 45.600, saldo 0 |
| En liquidación | Tambo San Julián, Tambo Portachuelo, Tambo Buena Vista | Diego tiene pendiente la conformidad en los tres: cobrar, reclamar o el pago fallido (cuenta terminada en `0000`) |
| Vendido | Engorde Yapacaní, Engorde San Pedro, Engorde Fernández Alonso | El analista calcula y aprueba la liquidación |
| En ejecución | Engorde Chiquitania, Engorde Concepción, Engorde San Javier (Marta); Tambo El Torno (Jorge) | Avance observado e incidencia abierta; Concepción con la incidencia validada; San Javier con el reclamo al seguro presentado; El Torno con un salto de litros mayor al 30 % |
| En compra y traslado | Recría Cuatro Cañadas, Recría San Ramón, Recría Guarayos (con compra, sin guía); Recría La Guardia, Recría Saavedra (sin compra) | Registrar la compra y la guía GMA (una vencida da 409) e iniciar la ejecución |
| En financiamiento, cerca del mínimo | Engorde Okinawa, Engorde Colpa Bélgica, Engorde Puerto Pailas | Una inversión completa el mínimo y el Administrador adelanta el cierre |
| En financiamiento | Tambo Santa Rosa (riesgo alto, cierra en una semana), Tambo Samaipata, Engorde San José de Chiquitos | Catálogo, simulador e invertir |
| Cerrado sin fondos | Engorde Ascensión, Engorde Puerto Suárez | Devolución de aportes (los cierra la API sola, en menos de un minuto después de cargar) |
| En revisión | Lechería Cotoca, Engorde Comarapa, Tambo Vallegrande, Engorde Charagua | Evaluar con visita y checklist, y publicar |
| Observado y rechazado | Engorde Montero, Engorde Camiri (borrador observado); Cría Roboré (rechazado) | Motivos del analista |
| Borrador | Engorde Lagunillas | Completar la ficha y enviarla |

La semilla de la API además crea dos borradores del productor de prueba (`productor@p11.local`): «Engorde Chiquitania 2026» y «Tambo Warnes». Para crear un proyecto en vivo conviene otro nombre, por ejemplo «Engorde San Matías».
