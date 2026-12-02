# Gestión: sprints y planificación

Cada sprint tiene su carpeta, con un `README.md` (alcance, requerimiento → endpoint → pantalla → prueba, y guion de la demo) y la evidencia de la entrega (`capturas/`).

| Sprint | Fecha | Alcance | Carpeta |
|---|---|---|---|
| 0 — Planificación | 25/10/2026 | Perfil del proyecto, equipo, sprints y product backlog (MoSCoW) | [`Sprint_0/`](Sprint_0/) |
| 1 — MV1 | 06/11/2026 | Registro con OTP, verificación de identidad (simulada), inicio de sesión y roles, postulación en borrador | [`Sprint_1/`](Sprint_1/) |
| 2 — MV2 | 20/11/2026 | Evaluación y publicación, catálogo, simulador, inversión con cupo y pago QR simulado | [`Sprint_2/`](Sprint_2/) |
| 3 — Flujo completo | 04/12/2026 | Ronda, compra y traslado, avance sin señal, incidencias, expediente, liquidación, pago y portafolio | [`Sprint_3/`](Sprint_3/) |
| Defensa final | 11/12/2026 | Defensa del proyecto | — |

El Excel [`Gestion_de_Sprints.xlsx`](Gestion_de_Sprints.xlsx) es el único vigente: perfil, backlog, seguimiento, burndown y tablero.

## Sprint 0

| Archivo | Qué es |
|---|---|
| [`Gestion_de_Sprints.xlsx`](Gestion_de_Sprints.xlsx) | Plantilla «Formato Proyecto» llena: justificación, alcances, equipo, sprints y backlog ordenado por prioridad. Versión 1.3: los RF de los tres sprints terminados y tres hojas nuevas («Tablero», «Seguimiento» y «Burndown»). «Responsable» es el autor del commit; el historial de versiones está en la hoja «Requerimientos». |
| [`Sprint_0/Plantilla_de_la_Catedra.xlsx`](Sprint_0/Plantilla_de_la_Catedra.xlsx) | La plantilla original de la cátedra, vacía |
| [`Sprint_0/Propuesta_de_Estimaciones.xlsx`](Sprint_0/Propuesta_de_Estimaciones.xlsx) | Propuesta de puntos de historia para completar las estimaciones (no se entregó) |

Roles: Sergio (Scrum Master), Matías (Product Owner), Julio y Brandon (Desarrolladores).

## Sprint 2

| Archivo | Qué es |
|---|---|
| [`../08_Entregas/Proyecto_de_Sistemas/Entrega_Sprint_2.pdf`](../08_Entregas/Proyecto_de_Sistemas/Entrega_Sprint_2.pdf) | PDF de la entrega (APA), versión 2 del 24/11/2026: planificación del equipo (las hojas del Excel v1.2 tal cual), diagrama de casos de uso (versión del docente), modelo de negocio propuesto y acceso al repositorio. Lo genera `_generador/build.py --excel` en la carpeta `05_Entregas/04_Sprint2_MV2/` de DATOS; la versión del 20/11 queda ahí. |

## Evidencia de cada sprint

Las capturas van en `Sprint_N/capturas/` (las del recorrido completo de los Sprints 1 y 2 están en [`../07_Guias/capturas/`](../07_Guias/capturas/)), numeradas en el orden del guion de la demo (`01-registro-formulario.png`, `02-otp-pantalla.png`…), así se leen en el mismo orden en que se presentan.
