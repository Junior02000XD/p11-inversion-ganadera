# Patrones de diseño (Ingeniería de Software)

## Documentos

| Familia | Fecha | Informe grupal | Guía de estudio (exposición) | Guía de la demo en vivo |
|---|---|---|---|---|
| Creacionales | 03/11 | [PDF](Informes/creacionales-informe.pdf) · [ODT](Informes/creacionales-informe.odt) · con citas: [PDF](Informes/creacionales-informe-con-citas.pdf) · [ODT](Informes/creacionales-informe-con-citas.odt) | [PDF](Guias/creacionales-guia-estudio.pdf) · [HTML](Guias/creacionales-guia-estudio.html) | [creacionales-guia-demo.md](Guias/creacionales-guia-demo.md) |
| Estructurales | 09/11 | [PDF](Informes/estructurales-informe.pdf) · [ODT](Informes/estructurales-informe.odt) | [PDF](Guias/estructurales-guia-estudio.pdf) · [HTML](Guias/estructurales-guia-estudio.html) | [estructurales-guia-demo.md](Guias/estructurales-guia-demo.md) |
| Comportamiento | 13/11 | [PDF](Informes/comportamiento-informe.pdf) · [ODT](Informes/comportamiento-informe.odt) | [PDF](Guias/comportamiento-guia-estudio.pdf) · [HTML](Guias/comportamiento-guia-estudio.html) | [comportamiento-guia-demo.md](Guias/comportamiento-guia-demo.md) |

Los tres grupos juntos, con el problema, la solución, el código y la prueba de cada patrón: [`../08_Entregas/Ing_de_Software/`](../08_Entregas/Ing_de_Software/).

Más documentos:
- la consigna de las dinámicas: [`consigna-dinamica-patrones.pdf`](consigna-dinamica-patrones.pdf);
- el análisis de partida de los creacionales: [`Informes/creacionales-analisis-inicial.pdf`](Informes/creacionales-analisis-inicial.pdf);
- las clases de cada familia dibujadas en UML: hojas 4 a 6 de [`../03_Diagramas/05_Clases/Clases.mdj`](../03_Diagramas/05_Clases/Clases.mdj), o sus PNG en [`../03_Diagramas/05_Clases/png/`](../03_Diagramas/05_Clases/png/).

Las guías de demo entran con cuentas de la base local:
- `analista@p11.local` y `admin@p11.local` las crea la semilla en cualquier máquina (las contraseñas están en `appsettings.Development.json`);
- las de Luis Pérez y María Rojas existen solo en la base donde se registraron. En otra máquina, registrá un productor y un inversionista nuevos siguiendo el guion del [Sprint 1](../06_Gestion/Sprint_1/README.md).

# Patrones creacionales

Implementación de los patrones creacionales elegidos en el análisis grupal (§9, «Selección de patrones creacionales»). Cada fila enlaza el patrón con su código, el requerimiento que lo motiva y la prueba que lo demuestra. Rutas relativas a `apps/api/`.

| Patrón | Prioridad (§9) | Dónde | RF | Prueba | Estado |
|---|---|---|---|---|---|
| Factory Method | Media | `apps/api/Models/Projects/CreadorProyecto.cs` (creador), `ProyectoGanadero.cs` (productos), `SelectorCreadorProyecto`, registro en `Program.cs` | RF-07 | `tests/api/Patterns/FactoryMethodTests.cs`, `Integration/ProyectosTests.cs` | En uso (`POST /api/proyectos`) |
| Builder | Alta | `apps/api/Models/Dossiers/ConstructorExpediente.cs`; director `Services/Dossiers/ArmadorExpediente.cs` | RF-22 | `tests/api/Patterns/BuilderTests.cs`, `Integration/LiquidacionTests.cs` | En uso (`GET /api/expedientes/{id}`) |
| Prototype | Alta | `apps/api/Models/Simulation/ConfiguracionEscenario.cs`, usado por `Services/Simulation/SimuladorEscenarios.cs` | RF-12 | `tests/api/Patterns/PrototypeTests.cs`, `Integration/CatalogoTests.cs` | En uso (`POST /api/catalogo/{id}/simulacion`) |
| Configuración inyectada (en lugar de Singleton) | Baja | `apps/api/Configuration/Opciones.cs` + `AddOptions<…>().ValidateOnStart()` en `Program.cs` | RF-02, RNF-01, RNF-02 | `tests/api/Patterns/ConfiguracionInyectadaTests.cs` | En uso |
| Abstract Factory | Baja (opcional) | — | RF-18/19 | — | No se implementa hasta validar que las familias de validadores varían juntas (§8.2) |

## Cómo se aplica cada uno

**Factory Method (RF-07).**
- `CreadorProyecto.CrearBorrador()` es el flujo común: asigna los datos generales, valida y deja la ficha en Borrador.
- `FabricarProyecto()` es el método fábrica, y cada línea lo redefine: `CreadorProyectoEngorde` produce un `ProyectoEngorde` con animales y pesos; `CreadorProyectoLecheria`, un `ProyectoLecheria` con vacas, litros y precio.
- Se justifica porque los productos tienen **conducta propia**: cada uno valida sus invariantes en `ValidarLinea()`, por ejemplo «peso meta mayor al inicial». Es la condición que el análisis puso en §8.1 para no quedarse en una fábrica simple.
- El controlador no decide qué clase instanciar: le pide el creador al `SelectorCreadorProyecto`, que recibe los creadores por inyección de dependencias.

**Builder (RF-22).**
- `IConstructorExpediente` ofrece los pasos (ficha, documentos, eventos y `MarcarVersionCierre`) y `Construir()` entrega una `VistaExpediente` inmutable con la cronología ordenada.
- `Construir()` verifica que todo pertenezca al mismo proyecto y que una versión de cierre tenga venta y liquidación.
- Se usa un constructor por solicitud; reutilizarlo después de `Construir()` lanza una excepción. No persiste nada: la historia la guardan los servicios y la bitácora (RNF-03).

**Prototype (RF-12).** `ConfiguracionEscenario.Clonar()` aplica la política de copia del §8.4:
- duplica las colecciones modificables (supuestos y riesgos);
- copia los valores inmutables;
- da un `IdSimulacion` nuevo y descarta el resultado anterior.

`PreparadorEscenarios.Preparar()` obtiene las variantes pesimista, esperada y optimista sin tocar la base. Cada resultado lleva la advertencia «Estimación, no rentabilidad garantizada» (RNF-06). La comisión y la parte del productor se descuentan con la misma `IReglaReparto` que la liquidación.

**Configuración inyectada.** No hay `Instance` estática. Cada sección del `appsettings.json` (`ReglasSeguridad`, `Otp`, `Archivos`, `Jwt`, `Correo`, `Verificacion`, `Plazos`, `ReglasNegocio`) se valida al arrancar: una clave de cifrado inválida impide iniciar la API. Los servicios la reciben como `IOptions<T>` explícito, y las pruebas la sustituyen sin estado global (§8.5).

# Patrones estructurales

Dinámica grupal del 09/11. De los siete patrones del catálogo GoF, seis quedaron en el código con sus pruebas. Flyweight no se implementa: el análisis concluyó que no hace falta (ver abajo).

| Patrón | Dónde | RF | Prueba | Estado |
|---|---|---|---|---|
| Adapter | `apps/api/Services/Email/CorreoSmtpService.cs` | RF-01, RF-02, RF-04 | `tests/api/Patterns/AdapterTests.cs` | En uso (OTP y avisos) |
| Decorator | `Services/Files/AlmacenDisco.cs` + `AlmacenCifrado.cs`; `Services/Email/CorreoConReintentos.cs`; composición en `Program.cs` | RNF-02, RF-01 | `Patterns/DecoratorTests.cs`, `Integration/VerificacionTests.cs` | En uso |
| Proxy (de protección) | `Services/Documents/VisorDocumentos.cs` + `VisorDocumentosProxy.cs` | RNF-02, RF-05 | `Patterns/ProxyTests.cs` | En uso (`GET /api/analista/archivos/{id}`, `GET /api/productor/documentos/{id}/archivo`) |
| Facade | `Services/Verification/VerificacionService.cs` | RF-03, RF-04 | `Integration/VerificacionTests.cs` | En uso (`VerificacionController`, `AnalistaController`) |
| Bridge | `Services/Notifications/` (`Aviso`, `AvisoVerificacion`, `AvisoBloqueo` × `ICanalAviso`, `CanalCorreo`, `CanalTelegram`) | RF-02, RF-04, RF-20 | `Patterns/BridgeTests.cs` | En uso por correo; Telegram listo y probado, sin usuarios vinculados |
| Composite | `apps/api/Models/Settlements/` | RF-23 | `Patterns/CompositeTests.cs`, `Integration/LiquidacionTests.cs` | En uso (`POST /api/liquidaciones/{id}/calcular`) |
| Flyweight | — | RF-18 | — | No aplica |

## Cómo se aplica cada uno

**Adapter.** El sistema solo conoce `ICorreoService.EnviarAsync(para, asunto, cuerpo)`. `CorreoSmtpService` traduce esa llamada a `SmtpClient`, `MailMessage` y las credenciales de .NET. Ni `OtpService` ni los avisos saben que existe SMTP. Para pasar a MailKit, que es lo que Microsoft recomienda en lugar de `SmtpClient`, basta otro adaptador. La pasarela QR (RF-15) y el proveedor de identidad (RF-03) seguirán la misma forma.

**Decorator.**
- `AlmacenCifrado` envuelve a cualquier `IAlmacenArchivos`: cifra con AES-256-GCM antes de pasarle los bytes y descifra al leer. `AlmacenDisco` solo escribe en la carpeta.
- El formato en disco no cambió (nonce · tag · cifrado), así que los archivos que ya estaban se siguen leyendo; hay una prueba que lo comprueba.
- `CorreoConReintentos` envuelve al SMTP. Ante un corte breve, el OTP del registro ya no se pierde.

**Proxy.** `VisorDocumentosProxy` tiene la misma interfaz que el visor real y se pone delante de él:
- deja abrir un documento solo a su dueño, a un analista o al administrador;
- registra cada acceso;
- a cualquier otro le responde 404, como si el documento no existiera.

La regla depende del documento y no solo del rol, por eso `[Authorize(Roles = …)]` no alcanza. Desde RF-22, la evidencia de un proyecto la abren también su productor y quienes pagaron en él (`AccesoProyectos`).

**Facade.** `VerificacionService` ofrece dos operaciones, `EnviarAsync` y `DecidirAsync`. Esconde el almacén cifrado, el proveedor de identidad, el umbral, el historial, el guardado y el aviso. Antes, los dos controladores repetían la secuencia «cambiar estado → guardar → notificar».

**Bridge.** `Aviso` define qué se dice (asunto, cuerpo y si es urgente) e `ICanalAviso` define por dónde llega. Un aviso nuevo (como `AvisoIncidencia`, RF-20, o `AvisoRonda`, RF-17, en `AvisosProyecto.cs`) sirve para todos los canales, y un canal nuevo (push en Android) sirve para todos los avisos. `CanalTelegram` no está registrado en `Program.cs` porque los usuarios todavía no tienen un chat vinculado. El OTP sigue yendo solo por correo, porque su función es comprobar que el correo es del usuario.

**Composite.** `ConceptoLiquidacion` puede ser un `ConceptoSimple` o un `GrupoConceptos`; por ejemplo, Costos contiene Sanidad, que contiene Vacunas y Veterinario. `CalculoLiquidacion` calcula ingresos − costos − pérdidas − comisión y arma el detalle sin distinguir entre uno y otro. No se guarda: el resultado pasa a la entidad `Liquidacion`.

**Flyweight (no aplica).** Compartir los datos de la raza entre los animales de un lote ahorraría unos 100 bytes por animal: de 30 KB a 1 MB en los casos realistas. La base de datos ya guarda la raza una sola vez y el seguimiento (RF-18) se registra por lote.

# Patrones de comportamiento

Dinámica grupal del 13/11. Son los nueve patrones de la consigna. Cinco tienen código nuevo, dos ya estaban en el código (Template Method e Iterator) y dos no se aplican (Mediator y Memento). Los cuatro primeros trabajan juntos en el ciclo de vida del proyecto (RF-09, RF-10), que es lo que se muestra en la demo.

| Patrón | Dónde | RF | Prueba | Estado |
|---|---|---|---|---|
| State | `apps/api/Models/Projects/States/EstadoFicha.cs`; operaciones en `ProyectoGanadero` | RF-08, RF-09, RF-10 (EST-3) | `Patterns/StateTests.cs` | En uso |
| Chain of Responsibility | `Services/Projects/RequisitosEnvio.cs`, `Services/Operations/ReglasAvance.cs` | RF-04, RF-05, RF-08, RF-19 | `Patterns/ChainOfResponsibilityTests.cs`, `Integration/ProyectosTests.cs`, `OperacionTests.cs` | En uso (enviar a evaluación y registrar un avance) |
| Command | `Services/Projects/ComandosProyecto.cs` + `GestorCicloProyecto.cs` (invocador); bitácora `HistorialProyecto` | RF-09, RNF-03 | `Patterns/CommandTests.cs` | En uso (`POST /api/analista/proyectos/{id}/decision`) |
| Observer | `Services/Projects/ObservadoresProyecto.cs` (`AvisarAlProductor`, `AvisarALosAnalistas`); registro en `Program.cs` | RF-09 | `Patterns/ObserverTests.cs`, `Integration/EvaluacionProyectosTests.cs` | En uso (avisos en Mailpit) |
| Strategy | `Models/Settlements/ReglaReparto.cs` (`IReglaReparto`, `RepartoConProductor`) y `Services/Settlements/PasarelaPagos.cs` (`IPasarelaPagos`) | RF-12, RF-23, RF-25 | `Patterns/StrategyTests.cs` | En uso (simulador, liquidación y pagos) |
| Template Method | `ProyectoGanadero.Validar()` → `ValidarLinea()`; `CreadorProyecto.CrearBorrador()`; `Aviso.EnviarAsync()` | RF-07, RF-08, RF-02, RF-04 | `Patterns/TemplateMethodTests.cs` | Ya estaba en el código |
| Iterator | `GrupoConceptos.Detalle()` (`yield`), `ValidarLinea()`; `IEnumerable`/LINQ | RF-23 | `Patterns/IteratorTests.cs` | Lo da C#; no se escribe un iterador a mano |
| Mediator | — | RF-13 a RF-16 | — | No aplica |
| Memento | — | RF-07, RF-12 | — | No aplica |

## Cómo se aplica cada uno

**State (EST-3).**
- Antes, el estado era solo un enum y la regla «solo un borrador se envía» estaba en el controlador.
- Ahora cada estado es una clase (diez, de `EnBorrador` a `Liquidado`) que dice qué operaciones admite y a cuál pasa. Lo que no admite lanza `TransicionInvalidaException` y la API responde 409 con el motivo, por ejemplo «Un proyecto en financiamiento no se puede rechazar.».
- La base sigue guardando el enum; `EstadoFicha.ObtenerPorValor(valor)` devuelve el objeto. `Estado` tiene `private set`: solo cambia con las operaciones del proyecto.
- Los seis estados de operación y cierre se sumaron como clases nuevas, sin tocar las anteriores. La verificación de identidad (EST-1) no se pasó a State: tiene cuatro estados y dos decisiones, y el chequeo cabe en una línea.

**Chain of Responsibility.** Para enviar la ficha a evaluación hay tres requisitos: ficha completa (RF-08), productor verificado (RF-04) y documentos del predio aprobados (RF-05). Cada uno es un eslabón; el primero que no se cumple responde y corta la cadena. Los mensajes son los mismos de antes. La cadena se arma en un solo lugar (`RequisitosEnvio`), de lo más barato a lo más caro. RF-19 usa otra cadena (`ReglaAvance`): fecha, cabezas, ganancia diaria y litros; el primero fuera de rango deja el avance observado.

**Command.** Cada acción sobre el proyecto es un objeto (`EnviarARevision`, `ObservarProyecto`, `RechazarProyecto`, `AprobarYPublicarProyecto`, `CerrarRondaProyecto`… diez en total) con quién la pide y por qué. `GestorCicloProyecto` las ejecuta todas igual: aplica la transición, guarda una fila en `HistorialProyecto` (RNF-03) y avisa a los observadores. No hay «deshacer»: lo decidido es evidencia.

**Observer.** `GestorCicloProyecto` no sabe quién se entera de los cambios: recibe la lista de `IObservadorProyecto` del contenedor. `AvisarAlProductor` le manda la decisión (con las observaciones) y `AvisarALosAnalistas` avisa cuando entra un proyecto a revisión. Si un aviso falla, se registra y la decisión no se revierte.

**Strategy.** La ERS deja el reparto de utilidades por acordar con el cliente. `CalculoLiquidacion` y el simulador reciben una `IReglaReparto`; hoy es `RepartoConProductor` (el productor cobra su % de la utilidad neta, 0 si hay pérdida). Otra regla será otra clase. `IPasarelaPagos` funciona igual. `IVerificadorIdentidad` ya funcionaba igual: `VerificacionService` usa el simulado y el proveedor real lo reemplazará.

**Template Method (ya estaba).** `ProyectoGanadero.Validar()` aplica las reglas comunes y llama a `ValidarLinea()`, que redefine cada línea. `CreadorProyecto.CrearBorrador()` es el método plantilla que llama al Factory Method. `Aviso.EnviarAsync()` arma el mensaje y cada aviso pone su `Asunto` y su `Cuerpo`.

**Iterator (ya estaba).** C# lo trae con `IEnumerable` y `yield`. `GrupoConceptos.Detalle()` recorre el árbol del Composite en preorden sin mostrar cómo guarda sus hijos, y cada recorrido es independiente. El catálogo paginado (RF-11) lo resolverá EF con `Skip`/`Take`.

**Mediator (no aplica).** El candidato era el flujo de inversión (reserva, contrato, pago, participación: RF-13 a RF-16). Son pasos en secuencia y no objetos que conversan entre sí; alcanza con una Facade (como `VerificacionService`) y con Observer para los avisos. Una biblioteca como MediatR agregaría una indirección más sin resolver nada.

**Memento (no aplica).** No hay requisito de deshacer. El simulador (RF-12) ya conserva la configuración base gracias a Prototype, y la historia del proyecto se guarda en la base (`HistorialProyecto`, RNF-03), no en instantáneas en memoria. Sería útil si el cliente pide comparar la ficha observada con la corregida.
