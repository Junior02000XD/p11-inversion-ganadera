# Sprints (Proyecto de Sistemas 1)

Cada sprint tiene su carpeta, con un `README.md` (alcance, requerimiento → endpoint → pantalla → prueba, y guion de la demo) y la evidencia de la entrega (`capturas/`).

| Sprint | Fecha | Alcance | Carpeta |
|---|---|---|---|
| 0 — Planificación | 25/10/2026 | Perfil del proyecto, equipo, sprints y product backlog (MoSCoW) | [`sprint-0/`](sprint-0/) |
| 1 — MV1 | 06/11/2026 | Registro con OTP, verificación de identidad (simulada), inicio de sesión y roles, postulación en borrador | [`sprint-1/`](sprint-1/) |
| 2 — MV2 | 20/11/2026 | Evaluación y publicación, catálogo, simulador, inversión con cupo y pago QR simulado | [`sprint-2/`](sprint-2/) |
| 3 — Flujo completo | 04/12/2026 | Ronda, compra y traslado, avance sin señal, incidencias, expediente, liquidación, pago y portafolio | [`sprint-3/`](sprint-3/) |
| Defensa final | 11/12/2026 | Defensa del proyecto | — |

## Sprint 0

| Archivo | Qué es |
|---|---|
| [`sprint-0/formato-proyecto.xlsx`](sprint-0/formato-proyecto.xlsx) | Plantilla «Formato Proyecto» llena: justificación, alcances, equipo, sprints y backlog ordenado por prioridad. Versión 1.3: los RF de los tres sprints terminados y tres hojas nuevas («Tablero», «Seguimiento» y «Burndown»). «Responsable» es el autor del commit; el historial de versiones está en la hoja «Requerimientos». |
| [`sprint-0/formato-proyecto-plantilla.xlsx`](sprint-0/formato-proyecto-plantilla.xlsx) | La plantilla original de la cátedra, vacía |
| [`sprint-0/propuesta-estimaciones.xlsx`](sprint-0/propuesta-estimaciones.xlsx) | Propuesta de puntos de historia para completar las estimaciones (no se entregó) |

Roles: Sergio (Scrum Master), Matías (Product Owner), Julio y Brandon (Desarrolladores).

## Sprint 2

| Archivo | Qué es |
|---|---|
| [`sprint-2/entrega-sprint-2.pdf`](sprint-2/entrega-sprint-2.pdf) | PDF de la entrega (APA), versión 2 del 24/11/2026: planificación del equipo (las hojas del Excel v1.2 tal cual), diagrama de casos de uso (versión del docente), modelo de negocio propuesto y acceso al repositorio. Lo genera `_generador/build.py --excel` en la carpeta `05_Entregas/04_Sprint2_MV2/` de DATOS; la versión del 20/11 queda ahí. |

## Evidencia de cada sprint

Las capturas van en `sprint-N/capturas/` (las del recorrido completo de los Sprints 1 y 2 están en [`../guia/capturas/`](../guia/capturas/)), numeradas en el orden del guion de la demo (`01-registro-formulario.png`, `02-otp-pantalla.png`…), así se leen en el mismo orden en que se presentan.
