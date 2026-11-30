# Documentación de Bovium

Cada carpeta es un tema y van en el orden en que se hizo el proyecto. Todo está en su **versión vigente**; lo reemplazado está en [`99_Anteriores/`](99_Anteriores/) y en el historial de git.

| Carpeta | Qué hay | Abre primero |
|---|---|---|
| [`01_Requisitos/`](01_Requisitos/) | Especificación de requerimientos (ERS): qué hace el sistema | [`ERS.pdf`](01_Requisitos/ERS.pdf) |
| [`02_Analisis/`](02_Analisis/) | PESTEL, Canvas, modelo de negocio y BPMN | [`Modelo_de_Negocio.pdf`](02_Analisis/Modelo_de_Negocio/Modelo_de_Negocio.pdf) |
| [`03_Diagramas/`](03_Diagramas/README.md) | Los 9 diagramas UML, el DER y los mockups, uno por carpeta | [índice de diagramas](03_Diagramas/README.md) |
| [`04_Diseno/`](04_Diseno/) | Modelo de diseño: todos los diagramas explicados en un documento | [`Modelo_de_Diseno.pdf`](04_Diseno/Modelo_de_Diseno.pdf) |
| [`05_Patrones/`](05_Patrones/README.md) | Patrones de diseño: cuáles, dónde están en el código y qué prueba los demuestra | [`Patrones_de_Diseno.pdf`](05_Patrones/Patrones_de_Diseno.pdf) |
| [`06_Gestion/`](06_Gestion/README.md) | Excel de sprints y lo que se hizo en cada uno | [`Gestion_de_Sprints.xlsx`](06_Gestion/Gestion_de_Sprints.xlsx) |
| [`07_Guias/`](07_Guias/README.md) | Guía de estudio del proyecto y guía de la API | [`guia-de-estudio.html`](07_Guias/guia-de-estudio.html) |
| [`08_Entregas/`](08_Entregas/) | Lo que se entregó en cada materia | la carpeta de la materia |
| [`99_Anteriores/`](99_Anteriores/) | ERS 2.0, especificación ASA1 y Documento de Diseño del 27/10, como se entregaron | — |
| [`cronograma.md`](cronograma.md) | Fechas de entrega | — |

## Busco…

| Busco | Está en |
|---|---|
| Un diagrama para verlo o imprimirlo | `03_Diagramas/<diagrama>/<Diagrama>.pdf` |
| Un diagrama para editarlo | el `.mdj` de la misma carpeta (StarUML) |
| Una imagen para una presentación | la carpeta `png/` de ese diagrama |
| Un diagrama con los requerimientos marcados | el `_con_RF.mdj` de la misma carpeta |
| Las tablas de la base | [`03_Diagramas/10_DER/DER.pdf`](03_Diagramas/10_DER/DER.pdf) |
| Qué requerimiento está en qué pantalla y prueba | [`06_Gestion/Sprint_3/`](06_Gestion/Sprint_3/README.md) y la ERS |
| El guion de la demo | [`06_Gestion/Sprint_3/README.md`](06_Gestion/Sprint_3/README.md) |
| Qué le toca a cada integrante | [`06_Gestion/Sprint_3/Tareas_del_Equipo.md`](06_Gestion/Sprint_3/Tareas_del_Equipo.md) |
| Las capturas de la aplicación | [`07_Guias/capturas/`](07_Guias/capturas/) |

## Reglas

- **Carpetas y documentos** en `Pascal_Con_Guion`, sin fecha, materia ni autor: la fecha la da git. Las carpetas de tema llevan número.
- **El editable y su PDF van juntos, con el mismo nombre** (`Clases.mdj`, `Clases.pdf`).
- **Una sola versión por archivo.** Se reemplaza con el mismo nombre. Lo que ya se entregó y cambió pasa a `99_Anteriores/`.
- Si cambias un diagrama, actualiza también su PDF, sus PNG y su versión con RF ([cómo](03_Diagramas/README.md#cómo-cambiar-un-diagrama)).
