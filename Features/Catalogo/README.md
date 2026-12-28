# Catálogo

Muestra el catálogo como un árbol (categoría → subcategoría → modelo → producto) y en cada nivel dice cuántos
productos hay en venta y su precio mínimo y máximo. También da la ficha de un producto en el idioma pedido, con respaldo en inglés
cuando no hay traducción, y qué tan traducido está el catálogo en cada idioma.

Es parte del [requerimiento del catálogo internacional](../../docs/project/requirements/catalogo-internacional.md).

## Endpoints

Detalle en [docs/api/Catalogo.md](../../docs/api/Catalogo.md).

- `GET /api/v1/catalogo/arbol`: el árbol completo.
- `GET /api/v1/catalogo/categorias/{id}`: solo la rama de una categoría.
- `GET /api/v1/catalogo/productos/{id}?idioma=`: ficha del producto en ese idioma, o en inglés. Sin `idioma`, inglés.
- `GET /api/v1/catalogo/idiomas`: cuántos modelos están traducidos a cada idioma.

```bash
TOKEN=$(bash scripts/token.sh)
curl "http://localhost:8080/api/v1/catalogo/productos/771?idioma=es" -H "Authorization: Bearer $TOKEN"
```

```json
{
  "success": true,
  "result": {
    "productoId": 771,
    "nombre": "Mountain-100 Silver, 38",
    "numero": "BK-M82S-38",
    "color": "Silver",
    "estado": "FUERA_DE_VENTA",
    "precio": 3399.99,
    "categoria": "Bikes",
    "subcategoria": "Mountain Bikes",
    "modelo": "Mountain-100",
    "descripcion": "Top-of-the-line competition mountain bike. …",
    "idiomaSolicitado": "es",
    "idiomaEntregado": "en",
    "usoRespaldo": true
  },
  "message": "No hay descripción en 'es': se entrega en inglés.",
  "correlationId": "…",
  "timestamp": "…"
}
```

## Errores

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | `idioma` tiene menos de 2 o más de 6 caracteres |
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 404 | `CATEGORIA_NO_ENCONTRADA` | La categoría no existe |
| 404 | `IDIOMA_NO_ENCONTRADO` | El idioma no está en `Production.Culture` |

## El árbol (patrón Composite)

En los cinco niveles hay que responder lo mismo: cuántos hay en venta, precio mínimo y precio máximo. Usé el patrón
**Composite**: todo punto del árbol es un `NodoCatalogo`, y hay dos tipos.

- `HojaProducto`: un producto. Cuenta 1 si está en venta y 0 si no; su precio es a la vez el mínimo y el máximo.
- `GrupoCatalogo`: el catálogo, una categoría, una subcategoría o un modelo. No guarda números, se los pregunta a sus hijos y los
  combina (suma, el menor o el mayor). Sus hijos pueden ser grupos u hojas, le da igual.

```mermaid
flowchart TD
    R["Catálogo: 197 = 22 + 60 + 20 + 95"] --> A["Accessories: 22"]
    R --> B["Bikes: 60"]
    R --> C["Clothing: 20"]
    R --> D["Components: 95"]
    B --> MB["Mountain Bikes: suma de sus modelos"]
    MB --> M1["Mountain-200: suma de sus productos"]
    M1 --> P1["Mountain-200 Black, 38 (hoja)"]
    M1 --> P2["Mountain-200 Black, 42 (hoja)"]
```

SQL devuelve una fila por producto, con su categoría, subcategoría y modelo. `ConstruirArbol` recorre esas filas y usa
tres diccionarios para crear cada categoría, subcategoría y modelo una sola vez.

Los productos que no están en venta también salen, con `productosEnVenta: 0` y precios `null`, y no cuentan en los
niveles de arriba. La regla de "en venta" es la misma de CicloVida (`EstadosProducto.Desde`).

## El idioma

Las descripciones son del modelo, no del producto: "Mountain-100 Silver, 38" y "Mountain-100 Black, 42" comparten la
del modelo `Mountain-100`. Por eso los componentes, que no tienen modelo, no tienen descripción ni precio.

Para la ficha se traen la descripción en el idioma pedido y la de inglés. Si existe la del idioma pedido se entrega
esa; si no, la de inglés con `usoRespaldo: true`, y el `message` también lo avisa. El idioma se normaliza (`ES` y `es`
son lo mismo) y se busca con `RTRIM`, porque `CultureID` es `nchar(6)` y `'es'` se guarda como `'es    '`.

En AdventureWorks el español existe en `Culture` pero no tiene ninguna descripción, así que `idioma=es` siempre usa el
respaldo. Árabe, chino, francés, hebreo y tailandés están al 100 %.
