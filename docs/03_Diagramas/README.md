# Diagramas UML

Un diagrama por carpeta, con su PDF, su editable y sus imágenes juntos.

Antes de crear o cambiar un diagrama, leé [`Convenciones.md`](Convenciones.md): ahí están los 12 casos de uso, los actores, el vocabulario y cómo aparece el Sistema en cada tipo de diagrama.

## Los diagramas

| # | Diagrama | Ver | Editar | Imágenes | Hojas | Responsable | Qué muestra |
|---|---|---|---|---|---|---|---|
| 01 | Casos de uso | [PDF](01_Casos_de_Uso/Casos_de_Uso.pdf) | [mdj](01_Casos_de_Uso/Casos_de_Uso.mdj) | [png](01_Casos_de_Uso/png/) | 1 | Julio | 12 CU (Ing. de Software); es el alcance del producto |
| 01 | Casos de uso del sistema | [PDF](01_Casos_de_Uso/Casos_de_Uso_Sistema_v1_Docente.pdf) | [mdj](01_Casos_de_Uso/Casos_de_Uso_Sistema_v1_Docente.mdj) | [png](01_Casos_de_Uso/png/) | 1 | Julio | 17 CU (Proyecto de Sistemas), la versión que pidió el docente. Hay una [v2](01_Casos_de_Uso/Casos_de_Uso_Sistema_v2_Justificado.pdf) y su [defensa](01_Casos_de_Uso/Defensa_de_las_Versiones.md) |
| 02 | Actividad | [PDF](02_Actividad/Actividad.pdf) | [mdj](02_Actividad/Actividad.mdj) | [png](02_Actividad/png/) | 12 | Julio | Una hoja por CU |
| 03 | Secuencia | [PDF](03_Secuencia/Secuencia.pdf) | [mdj](03_Secuencia/Secuencia.mdj) | [png](03_Secuencia/png/) | 13 | Brandon | 12 CU y el reclamo al seguro; CU-07 a CU-12 con las clases del Sprint 3 |
| 04 | Colaboración | [PDF](04_Colaboracion/Colaboracion.pdf) | [mdj](04_Colaboracion/Colaboracion.mdj) | [png](04_Colaboracion/png/) | 13 | Brandon | Los mismos mensajes que Secuencia |
| 05 | Clases | [PDF](05_Clases/Clases.pdf) | [mdj](05_Clases/Clases.mdj) | [png](05_Clases/png/) | 6 | Sergio | Como está en el código; cada clase dice «tabla» o «calculada» |
| 06 | Objetos | [PDF](06_Objetos/Objetos.pdf) | [mdj](06_Objetos/Objetos.mdj) | [png](06_Objetos/png/) | 1 | Sergio | Un proyecto liquidado de la demo |
| 07 | Estados | [PDF](07_Estados/Estados.pdf) | [mdj](07_Estados/Estados.mdj) | [png](07_Estados/png/) | 5 | Matías | EST-1 a EST-5; EST-3 con los diez estados del proyecto |
| 08 | Componentes | [PDF](08_Componentes/Componentes.pdf) | [mdj](08_Componentes/Componentes.mdj) | [png](08_Componentes/png/) | 1 | Matías | Con su tecnología |
| 09 | Despliegue | [PDF](09_Despliegue/Despliegue.pdf) | [mdj](09_Despliegue/Despliegue.mdj) | [png](09_Despliegue/png/) | 1 | Julio | Dónde corre cada pieza |
| 10 | DER | [PDF](10_DER/DER.pdf) | [mmd](10_DER/) (Mermaid) | [png](10_DER/png/) | 4 | — | Las tablas reales: 22 del dominio y 36 claves foráneas |
| 11 | Mockups | [PDF](11_Mockups/Mockups.pdf) | [bmpr](11_Mockups/Mockups.bmpr) (Balsamiq) | [pantallas](11_Mockups/pantallas/) | 28 | Julio | Las pantallas por caso de uso |

Cada carpeta tiene lo mismo: el **PDF** con todas las hojas, el editable **`.mdj`** (StarUML), la versión **`_con_RF.mdj`** con los requerimientos marcados (menos Clases y Objetos) y la carpeta **`png/`** con una imagen por hoja. El modelo de negocio está en [`../02_Analisis/Modelo_de_Negocio/`](../02_Analisis/Modelo_de_Negocio/).

El **DER** es el plano de la base: si está ahí, la tabla existe. El de **Clases** es el plano del código y tiene además clases «calculadas», que no se guardan.


### Hojas del diagrama de clases

1. **Dominio 1**: identidad, proyecto e inversión.
2. **Dominio 2**: operación, cierre y dinero.
3. **Enumeraciones**: los estados y tipos.
4. **Patrones creacionales**: Factory Method, Builder y Prototype.
5. **Patrones estructurales**: Adapter, Decorator, Proxy, Facade, Bridge y Composite.
6. **Patrones de comportamiento**: State, Command, Observer, Chain of Responsibility y Strategy.

Las clases tienen los mismos nombres, atributos y operaciones que el código. `Usuario` es una sola clase con roles (ASP.NET Identity), sin subclases por rol. `ProyectoGanadero` es abstracta, con `ProyectoEngorde` y `ProyectoLecheria` en una sola tabla. La reserva, la firma, el pago y la participación son estados y campos de `Inversion`.

Las hojas 4 a 6 muestran las mismas clases que [`../patrones/README.md`](../05_Patrones/README.md) y los informes.

## Cómo cambiar un diagrama

1. Abre el `.mdj` en StarUML y haz el cambio. Si el diagrama tiene `_con_RF.mdj`, repítelo ahí.
2. Exporta cada hoja que tocaste (*File → Export Diagram As → PNG*) y reemplaza su imagen en `png/`, con el mismo nombre.
3. Exporta el PDF (*File → Export Diagrams to PDF*) y reemplaza el de la carpeta.
4. Abre un pull request que diga qué cambió y por qué.

Los `.mdj` de clases, secuencia, colaboración, estados, componentes y despliegue se generaron con scripts que Julio tiene fuera del repositorio. Si los cambias a mano, **avísale en el pull request**, para que el próximo cambio parta de tu versión.
