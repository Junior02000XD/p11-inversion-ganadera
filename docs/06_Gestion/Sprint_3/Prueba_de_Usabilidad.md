# Prueba de usabilidad y verificación web del Sprint 3

## Usabilidad (RNF-05)

Estado al 01/12/2026: pendiente de realizar con cinco personas sin experiencia ganadera. Criterio de aceptación: al menos 4 de 5 completan una inversión simulada de Bs 2.000 sin ayuda y en menos de 10 minutos.

Entregar a cada persona una cuenta de prueba con acceso a su código de firma en el buzón local. Desde la pantalla de inicio de sesión, decir únicamente: «Invierte Bs 2.000 en un proyecto de prueba y encuentra tu constancia». Iniciar el cronómetro al dar la consigna. Detenerlo cuando se muestre la constancia o la persona abandone. Registrar los obstáculos, las solicitudes de ayuda y el tiempo real. Usar una sesión nueva en cada intento y reservar combinaciones de cuenta y proyecto para que cada persona pueda identificar su inversión de Bs 2.000.

| Participante | ¿Completó sin ayuda? | Tiempo (mm:ss) | Dificultades observadas |
| --- | --- | --- | --- |
| Persona 1 | Pendiente | — | — |
| Persona 2 | Pendiente | — | — |
| Persona 3 | Pendiente | — | — |
| Persona 4 | Pendiente | — | — |
| Persona 5 | Pendiente | — | — |

Resultado del criterio: pendiente de las cinco sesiones.

## Firefox (RNF-08)

Verificación del 01/12/2026 en Windows, con Firefox 159.0 para Playwright en modo sin ventana. Web, API, SQL Server Express y Mailpit locales con datos de demostración.

Se inició sesión como inversionista, se abrió el catálogo, se invirtieron Bs 2.000 en Engorde Okinawa mediante reserva, firma con código recibido por correo y pago QR simulado. Se abrió la constancia tras el pago y apareció el proyecto en el portafolio. El recorrido completó los cuatro pasos solicitados en Firefox.

## Requerimientos verificados en la web

Fecha de verificación: 01/12/2026. Criterios consultados en la hoja «Requerimientos» de Gestión de Sprints.

| Requerimiento | Resultado observado |
| --- | --- |
| RF-11 · Catálogo | Aparecieron Engorde Okinawa y Tambo Santa Rosa sin filtro. Al seleccionar Engorde, quedó Okinawa y salió Santa Rosa. Una zona sin coincidencias mostró el mensaje de lista vacía. |
| RF-12 · Simulación | Con Bs 2.000 aparecieron los tres escenarios: pesimista, esperado y optimista. Con Bs 0 apareció «Indica un monto mayor a 0.». |
| RNF-06 · Transparencia | En el simulador apareció la advertencia de que la rentabilidad es una estimación. El portafolio mostró «La rentabilidad no está garantizada». La palabra «garantizada» aparece en una advertencia que niega una garantía, y el Excel puede aclarar esa redacción. La verificación cubre esas dos pantallas. |
| RF-17 · Rondas | Pailón Norte se mostró financiada. Ascensión tenía Bs 40.000 de un mínimo de Bs 210.000. La web bloqueó el intento de adelantar su cierre y explicó que debía esperarse hasta la fecha prevista. Se ajustó solo el vencimiento de esta ronda en la base local de QA para probar el cierre automático. Tras vencer, la web mostró «Ronda cerrada sin fondos» y la devolución de Bs 25.000 a la cuenta consultada. SQL confirmó ambos aportes en estado Devuelta (Bs 25.000 y Bs 15.000) y Mailpit recibió los dos avisos. |

## Diagrama de estados para la defensa

Una ronda financiada lleva el proyecto a compra y traslado. Tras confirmar la llegada del ganado, pasa a ejecución. Cuando el productor termina las ventas, pasa a Vendido y el analista puede iniciar la liquidación. Desde Vendido o En liquidación se puede reabrir la ejecución. Si todos los inversionistas cobraron, queda Liquidado, un estado final. Si la ronda vence por debajo del mínimo, el proyecto queda Cerrado sin fondos y se devuelven los aportes.

Las pruebas de estados ejercitan las operaciones sobre el proyecto en memoria. Una operación prohibida lanza TransicionInvalidaException y conserva el estado. El paso a Liquidado se prueba desde En liquidación.
