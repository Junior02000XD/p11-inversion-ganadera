# Proyecto Integrador Final (Ingeniería de Software, 02/12/2026)

Los cuatro entregables, todos sobre Bovium y con los mismos nombres que el código:

| # | Entregable | Archivo |
|---|---|---|
| 1 | Especificación de requerimientos (ERS 2.2), con la trazabilidad requerimiento → CU → endpoint → pantalla → prueba | [`../../01_Requisitos/ERS.pdf`](../../01_Requisitos/ERS.pdf) |
| 2 | Modelo de diseño: DER, clases, estados, actividad, secuencia, colaboración, componentes, despliegue e interfaz | [`../../04_Diseno/Modelo_de_Diseno.pdf`](../../04_Diseno/Modelo_de_Diseno.pdf), fuentes en [`../../03_Diagramas/README.md`](../../03_Diagramas/README.md) |
| 3 | Implementación de patrones: problema, solución, código y prueba de cada uno | [`../../05_Patrones/Patrones_de_Diseno.pdf`](../../05_Patrones/Patrones_de_Diseno.pdf) |
| 4 | Gestión de sprints: product backlog, sprint backlog, seguimiento, burndown y tablero | [`../../06_Gestion/Gestion_de_Sprints.xlsx`](../../06_Gestion/Gestion_de_Sprints.xlsx) |

La trazabilidad entre los cuatro usa los códigos `RF-xx` y `CU-xx`.

## Versión para la defensa (16/12/2026)

[`Entregables_Unificados.pdf`](Entregables_Unificados.pdf) junta los cuatro en un solo documento para imprimir (99 hojas Carta vertical): una sola portada, un índice único y numeración corrida. Los entregables van sin portada ni índice propios, y el Excel también va sin portada. Las tablas anchas de la ERS van escaladas al ancho, sin girar.

Cambios del 15/12: el diagrama de casos de uso del Modelo de diseño es el del docente (`Casos_de_Uso_Sistema_v1_Docente`), y las capturas de «Interfaz» van de a dos por hoja (antes 107 hojas, ahora 99).

Cambios desde la entrega del 02/12, todos por la app Android nativa:

- **ERS 2.2:** la sección 16 suma las pantallas y las pruebas de la app (RF-02, RF-11, RF-12, RF-18, RF-26, RNF-04 y RNF-08).
- **Modelo de diseño:** un párrafo sobre la app en «Arquitectura», Componentes v7 y Despliegue v6 con la app, CU-08 con la línea de vida «App del celular (PWA o Android)», la hoja 3 del DER con las claves hacia `Documentos`, y capturas de la app en «Interfaz».
- **Patrones** y **Excel:** sin cambios.

Se arma con `_generador/.venv/bin/python unificado.py` en la carpeta del Proyecto Integrador (DATOS), después de regenerar el diseño con `diseno.py` y convertir el Excel con `excel_pdf.py`. El `.venv` tiene PyMuPDF, que se usa para la numeración corrida.
