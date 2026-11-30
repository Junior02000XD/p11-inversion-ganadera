# Diagramas UML

Hay nueve diagramas UML y el DER, más el Modelo de Negocio que está en [`../analisis/`](../analisis/). Se editan con StarUML (`.mdj`). Para mirarlos alcanza con los PNG de [`figuras/`](figuras/), una carpeta por diagrama con un PNG por hoja.

Antes de crear o cambiar un diagrama, leé [`convenciones.md`](convenciones.md): ahí están los 12 casos de uso, los actores, el vocabulario y cómo aparece el Sistema en cada tipo de diagrama.

## Los diagramas

| # | Diagrama | Archivo | Hojas | Responsable | Relación con el código (30/11/2026) |
|---|---|---|---|---|---|
| 01 | Casos de uso (Ing. de Software) | [`uml/01-casos-de-uso.mdj`](uml/01-casos-de-uso.mdj) | 1 | Julio | 12 CU; es el alcance del producto, no cambia con el código |
| 01 | Casos de uso del sistema (Proy. de Sistemas 1) | [`v1-docente`](uml/01-casos-de-uso-sistema-v1-docente.mdj) y [`v2-justificado`](uml/01-casos-de-uso-sistema-v2-justificado.mdj) | 1 c/u | Julio | 17 CU, dos variantes; la defensa está en [`../diseno/defensa-casos-de-uso.md`](../diseno/defensa-casos-de-uso.md) |
| 02 | Actividad | [`uml/02-actividad.mdj`](uml/02-actividad.mdj) | 12 (una por CU) | Julio | Nombre Bovium; CU-07 a CU-12 revisados contra el código |
| 03 | Secuencia | [`uml/03-secuencia.mdj`](uml/03-secuencia.mdj) | 13 (12 CU + reclamo al seguro) | Brandon | **v7**: CU-07 a CU-12 con las clases y los métodos del Sprint 3; nombres nuevos en CU-01 a CU-06 |
| 04 | Colaboración | [`uml/04-colaboracion.mdj`](uml/04-colaboracion.mdj) | 13, misma numeración que Secuencia | Brandon | Igual que Secuencia (se derivan de los mismos mensajes) |
| 05 | Clases | [`uml/05-clases.mdj`](uml/05-clases.mdj) | 6: dominio 1 y 2, enumeraciones y 3 de patrones | Sergio | **v8**: todo el dominio como está en el código; cada clase lleva «tabla» o «calculada» |
| 06 | Objetos | [`uml/06-objetos.mdj`](uml/06-objetos.mdj) | 1 | Sergio | **v8**: un proyecto liquidado con una inversión de ejemplo (datos de la demo) |
| 07 | Estados | [`uml/07-estados.mdj`](uml/07-estados.mdj) | 5 (EST-1 a EST-5) | Matías | **v6**: EST-3 con los diez estados; inversión y liquidación como en el código |
| 08 | Componentes | [`uml/08-componentes.mdj`](uml/08-componentes.mdj) | 1 | Matías | Nombre Bovium y web instalable (PWA) |
| 09 | Despliegue | [`uml/09-despliegue.mdj`](uml/09-despliegue.mdj) | 1 | Julio | Igual que Componentes, en los nodos |
| 10 | DER | [`der/`](der/) (`.mmd` de Mermaid y `.svg`) | 4: todas las tablas y 3 por tema | — | Generado desde `INFORMATION_SCHEMA`: 22 tablas del dominio y 36 claves foráneas |

El **DER** es el plano de la base: si está ahí, la tabla existe. El de **Clases** es el plano del código y tiene además clases «calculadas», que no se guardan.

Mockups: [`mockups/mockups.bmpr`](mockups/mockups.bmpr) (Balsamiq Wireframes 4, 28 pantallas de celular, 12 CU). Para verlos sin Balsamiq están [`mockups/pantallas/`](mockups/pantallas/), una imagen por pantalla, y [`mockups/laminas/`](mockups/laminas/), una lámina por CU.

### Hojas del diagrama de clases

1. **Dominio 1**: identidad, proyecto e inversión.
2. **Dominio 2**: operación, cierre y dinero.
3. **Enumeraciones**: los estados y tipos.
4. **Patrones creacionales**: Factory Method, Builder y Prototype.
5. **Patrones estructurales**: Adapter, Decorator, Proxy, Facade, Bridge y Composite.
6. **Patrones de comportamiento**: State, Command, Observer, Chain of Responsibility y Strategy.

Las clases tienen los mismos nombres, atributos y operaciones que el código. `Usuario` es una sola clase con roles (ASP.NET Identity), sin subclases por rol. `ProyectoGanadero` es abstracta, con `ProyectoEngorde` y `ProyectoLecheria` en una sola tabla. La reserva, la firma, el pago y la participación son estados y campos de `Inversion`.

Las hojas 4 a 6 muestran las mismas clases que [`../patrones/README.md`](../patrones/README.md) y los informes.

## Versiones con trazabilidad

[`trazabilidad/`](trazabilidad/) tiene los mismos diagramas con las etiquetas `[RF-xx]` / `[RNF-xx]` en cada elemento: sirven para revisar la cobertura de requisitos. Los de `uml/` son las versiones limpias, las que se entregan. Clases y Objetos no tienen versión con trazabilidad. **Si cambiás un diagrama, cambiá también su versión en `trazabilidad/`.**

## Cómo cambiar un diagrama

1. Abrí el `.mdj` de `uml/` en StarUML y hacé el cambio.
2. Exportá cada hoja que tocaste (*File → Export Diagram As → PNG*) y reemplazá el PNG de esa hoja en `figuras/<NN-tipo>/`, con el mismo nombre.
3. Repetí el cambio en `trazabilidad/` si el diagrama tiene esa versión.
4. Abrí un Pull Request que diga qué cambió y por qué (por ejemplo: «Secuencia CU-06: un pago rechazado deja la inversión en Rechazada»).

Los `.mdj` de clases, secuencia, colaboración, estados, componentes y despliegue se generaron con scripts que Julio tiene fuera del repositorio. Si los cambiás a mano en StarUML, **avisale en el PR**, para que el próximo cambio parta de tu versión y no la pise.
