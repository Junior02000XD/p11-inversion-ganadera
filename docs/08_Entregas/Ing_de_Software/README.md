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

[`Entregables_Unificados.pdf`](Entregables_Unificados.pdf) junta los cuatro en un solo archivo para imprimir (107 hojas Carta vertical): portada, índice con la hoja donde empieza cada entregable y cada sección, y después los cuatro, cada uno con su portada y su numeración. Las tablas anchas de la ERS van escaladas al ancho, sin girar.

Cambios desde la entrega del 02/12, todos por la app Android nativa:

- **ERS 2.2:** la sección 16 suma las pantallas y las pruebas de la app (RF-02, RF-11, RF-12, RF-18, RF-26, RNF-04 y RNF-08).
- **Modelo de diseño:** un párrafo sobre la app en «Arquitectura», Componentes v7 y Despliegue v6 con la app, CU-08 con la línea de vida «App del celular (PWA o Android)», la hoja 3 del DER con las claves hacia `Documentos`, y capturas de la app en «Interfaz».
- **Patrones** y **Excel:** sin cambios.

Se arma con `_generador/unificado.py` en la carpeta del Proyecto Integrador (DATOS), después de convertir el Excel con `excel_pdf.py`.
