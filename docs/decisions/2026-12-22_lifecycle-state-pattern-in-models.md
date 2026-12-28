# ADR: Patrón State del ciclo de vida del producto dentro de `Models/`

- **Estado:** Aceptada
- **Fecha:** 2026-12-22
- **Decidido por:** Autor del proyecto
- **Etiquetas:** feature, Lifecycle, dominio, estructura

## Contexto

La feature `Lifecycle` gobierna el ciclo de vida de un producto del
catálogo (`Production.Product`). El estado no se guarda en una columna:
se deriva de dos fechas con `ProductStatus.From(SellEndDate, DiscontinuedDate)`
y puede ser `EN_VENTA`, `FUERA_DE_VENTA` o `DESCONTINUADO`.

Las transiciones permitidas son:

| Estado actual    | Retirar (`Withdraw`) | Relanzar (`Relaunch`) | Descontinuar (`Discontinue`)          |
|------------------|----------------------|-----------------------|---------------------------------------|
| `EN_VENTA`       | → `FUERA_DE_VENTA`   | `TRANSICION_INVALIDA` | `PRODUCTO_EN_VENTA` (primero retirar) |
| `FUERA_DE_VENTA` | `TRANSICION_INVALIDA` | → `EN_VENTA`          | → `DESCONTINUADO`                     |
| `DESCONTINUADO`  | `TRANSICION_INVALIDA` | `TRANSICION_INVALIDA` | `TRANSICION_INVALIDA`                 |

Estas reglas se implementaron con el **patrón State**: una clase base
abstracta `ProductState` cuyas acciones lanzan `TransicionInvalidaException`
por defecto, y tres subclases (`OnSaleState`, `OffSaleState`,
`DiscontinuedState`) que solo sobrescriben las transiciones que sí permiten.

Al revisar la arquitectura se detectó que esto choca con la **regla del
modelo anémico** (`optiplant-models` §4 y regla 7: *"No inheritance chains.
If you need polymorphism, that's domain logic → move it into a service"*):
`Models/` debe contener solo contenedores de datos, y estas clases tienen
herencia, métodos y lanzan excepciones.

## Decisión

Se mantiene el patrón State **en `Features/Lifecycle/Models/`**, como una
excepción explícita y acotada a la regla del modelo anémico:

- `ProductState.cs`, `OnSaleState.cs`, `OffSaleState.cs` y
  `DiscontinuedState.cs` viven en `Models/` con el namespace
  `semillero_catalogo_api.Features.Lifecycle.Models`.
- `LifecycleRow.cs` sigue siendo un DTO anémico (`class` con
  `{ get; set; }`) en la misma carpeta. Es lo único que mapea `ToDto<T>()`.
- Las clases de estado **no** tienen dependencias: nada de DI, `ILogger`,
  `IDatabaseContext` ni I/O. Solo deciden la transición y lanzan
  excepciones de dominio (`CatalogRuleException`).
- El servicio de la feature lee la fila, construye el estado con
  `ProductState.From(row)`, invoca la acción y persiste el resultado.

La excepción se aplica **solo** a esta feature. Las demás features siguen
la regla del modelo anémico sin cambios.

## Alternativas consideradas

### Opción A: mover las clases a una carpeta nueva (`States/` o `Domain/`)
- **A favor.** Separa visualmente la lógica de dominio de los DTO.
- **En contra.** Las únicas subcarpetas opcionales que permite
  `opc-project-structure` son `Queries/`, `Mappers/` y `Handlers/`.
  Una carpeta nueva rompe igualmente la convención de estructura y además
  obliga a cambiar los namespaces.
- **Por qué se descartó.** Cambia una violación por otra sin ganar nada.

### Opción B: eliminar el patrón y llevar las reglas al servicio
- **A favor.** Cumple la regla del modelo anémico sin excepciones. Con tres
  estados y tres acciones, un diccionario de transiciones y un método
  `EnsureCanMove` en `LifecycleService` caben en unas 15 líneas.
- **En contra.** Las reglas de cada estado quedan mezcladas con la orquestación
  del servicio (lectura, escritura en BD, respuesta). No permite practicar
  el patrón State, que es uno de los objetivos del reto del semillero.
- **Por qué se descartó.** El objetivo de la feature incluye aplicar el patrón
  State. Con él, cada estado declara qué puede hacer y todo lo demás queda
  prohibido por defecto en la clase base.

## Consecuencias

- **Positivo.** Cada estado es autocontenido y se lee de un vistazo.
  Agregar un estado nuevo es agregar una clase. Lo prohibido falla por
  defecto, así que una acción nueva no se habilita por accidente en ningún
  estado. Las clases son puras y se pueden probar con tests unitarios sin
  base de datos.
- **Negativo.** `Models/` de esta feature deja de ser solo datos, lo que
  contradice lo que un revisor espera según `opc-project-structure`.
  Hay cuatro archivos donde una tabla en el servicio bastaría.
  `TransicionesPermitidas` (en cada estado) y los `override` de las
  acciones deben mantenerse sincronizados a mano.
- **Pendientes.**
  - Enlazar este ADR desde `Features/Lifecycle/README.md` cuando se cree,
    y desde el comentario XML de `ProductState`.
  - Si las clases de estado llegan a necesitar dependencias (BD, logger,
    reloj), revisar la decisión en un ADR nuevo que la reemplace.

## Referencias

- [Features/CicloVida/Models/EstadoProducto.cs](../../Features/CicloVida/Models/EstadoProducto.cs)
- [Shared/EstadosProducto.cs](../../Shared/EstadosProducto.cs)
- [.claude/skills/optiplant-models/SKILL.md](../../.claude/skills/optiplant-models/SKILL.md): §4, la regla del modelo anémico
- [.claude/skills/opc-project-structure/SKILL.md](../../.claude/skills/opc-project-structure/SKILL.md): §3, las subcarpetas permitidas

## Nota posterior (2026-12-24)

El código se pasó a español. La decisión no cambia; solo los nombres:

| Nombre en este ADR | Nombre actual |
|---|---|
| `Features/Lifecycle/` | [Features/CicloVida/](../../Features/CicloVida/) |
| `ProductState` | `EstadoProducto` |
| `OnSaleState`, `OffSaleState`, `DiscontinuedState` | `EstadoEnVenta`, `EstadoFueraDeVenta`, `EstadoDescontinuado` |
| `Withdraw`, `Relaunch`, `Discontinue` | `Retirar`, `Reingresar`, `Descontinuar` |
| `AllowedTransitions` (llamada `TransicionesPermitidas` en este ADR) | `TransicionesPermitidas` |
| `LifecycleRow`, `LifecycleService` | `FilaCicloVida`, `CicloVidaService` |
| `ProductStatus.From`, `ProductState.From(row)` | `EstadosProducto.Desde`, `EstadoProducto.Desde(fila)` |
| `CatalogRuleException` | `ReglaCatalogoException` |
