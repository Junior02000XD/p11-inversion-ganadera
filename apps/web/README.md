# Bovium: cliente web — React + Vite + JavaScript

Consume la API (`apps/api`). Requiere Node.js 20.19 o superior. En desarrollo, Vite reenvía `/api` a https://localhost:7080, así que no hace falta configurar CORS.

```bash
cd apps/web
npm install
npm run dev      # http://localhost:5173 (con la API corriendo)
npm run build    # build de producción en dist/
npm run demo     # compila y sirve en :5173, con el modo sin conexión
```

Para apuntar a otra API: `API_URL=https://otra-url npm run dev`.

## Pantallas

El menú lateral tiene una pestaña por caso de uso del diagrama D1, con su nombre y en el mismo orden. La lista sale de [`src/casosDeUso.js`](src/casosDeUso.js), que también decide qué roles entran a cada una (el Administrador entra a todas). Las rutas están en [`src/main.jsx`](src/main.jsx) y las pantallas en `src/pages/`, una carpeta por módulo.

Públicas: `/ingresar` (RF-02), `/registro` (RF-01) y `/verificar-cuenta` (OTP, RNF-01).

| Caso de uso | Rutas | Roles (además del Administrador) |
|---|---|---|
| Registrar cuenta y verificar identidad | `/identidad` | Inversionista, Productor, Analista |
| Gestionar usuarios, roles y permisos | `/admin/usuarios` | — |
| Consultar bitácora de auditoría | `/admin/bitacora` | — |
| Postular proyecto | `/proyectos`, `/proyectos/nuevo`, `/proyectos/:id/editar`, `/proyectos/documentos` | Productor |
| Evaluar y publicar proyecto | `/evaluacion`, `/evaluacion/:id` | Analista |
| Explorar catálogo y simular escenarios | `/catalogo`, `/catalogo/:id` | Inversionista |
| Invertir en un proyecto | `/inversiones`, `/inversiones/nueva/:proyectoId`, `/inversiones/:id/contrato`, `/inversiones/:id/pago` | Inversionista |
| Cerrar ronda de financiamiento | `/rondas`, `/rondas/:id` | Productor, Inversionista |
| Registrar compra del ganado | `/compra` | Analista |
| Registrar traslado del ganado | `/traslado` | Analista |
| Registrar avance productivo | `/avance`, `/avance/pendientes` | Productor, Analista |
| Gestionar incidencias | `/incidencias`, `/incidencias/nueva`, `/incidencias/:id` | Productor, Analista |
| Gestionar reclamo al seguro | `/reclamos` | Analista |
| Liquidar proyecto | `/liquidacion` | Productor, Inversionista, Analista |
| Consultar expediente del proyecto | `/expedientes`, `/expedientes/:id` | Productor, Inversionista, Analista |
| Consultar portafolio | `/portafolio`, `/portafolio/:id` | Inversionista |

**Sin conexión (RNF-04).** La web es una PWA: `public/manifest.webmanifest` e íconos para instalarla, `public/sw.js` para abrirla sin red y `src/colaAvances.js` (IndexedDB) para guardar avances hasta reconectar. Las fotos grandes se achican antes (`src/fotos.js`). Fuera de `localhost` necesita HTTPS; en un celular por USB sirve `adb reverse tcp:5173 tcp:5173`.

En los casos de uso con varios actores, `VistaPorRol` muestra la vista de cada rol, y el Administrador elige cuál con «Ver como».

El token se guarda en `sessionStorage`: sobrevive a recargar la página, pero se pierde al cerrar la pestaña.
