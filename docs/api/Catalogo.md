# API de Catálogo

Permite navegar el catálogo por categorías viendo cuántos productos hay en venta y en qué rango de precios, y leer la
ficha de un producto en el idioma del cliente, con respaldo en inglés.

Implementación y patrón Composite: [Features/Catalogo/README.md](../../Features/Catalogo/README.md).

Los errores traen el código en `errors._code`:

```json
{
  "success": false,
  "message": "El idioma 'xx' no existe. Consulte los disponibles en /api/v1/catalogo/idiomas.",
  "correlationId": "…",
  "timestamp": "…",
  "errors": { "_code": ["IDIOMA_NO_ENCONTRADO"] }
}
```

Todos los endpoints pueden responder además 601 (falta el token o no es válido).

## Endpoints

### `GET /api/v1/catalogo/arbol`

- **Auth:** `[Authorize]`
- **Resumen:** el árbol del catálogo (catálogo → categoría → subcategoría → modelo → producto) con productos en venta y precio mínimo y máximo en cada nivel.
- **Necesidad:** armar el menú de navegación del catálogo con filtros de precio.

**Request:** sin parámetros.

**Respuesta:** `Response<NodoCatalogoDto>`. Cada nodo tiene la misma forma; los productos (hojas) tienen `hijos: []`.
Los productos que no están en venta también salen, con `productosEnVenta: 0`.
`precioMinimo` y `precioMaximo` son `null` cuando el nodo no tiene productos en venta. Precios en USD.

```json
{
  "success": true,
  "result": {
    "id": 0,
    "nombre": "Catálogo",
    "nivel": "CATALOGO",
    "productosEnVenta": 197,
    "precioMinimo": 2.29,
    "precioMaximo": 2443.35,
    "hijos": [
      {
        "id": 4,
        "nombre": "Accessories",
        "nivel": "CATEGORIA",
        "productosEnVenta": 22,
        "precioMinimo": 2.29,
        "precioMaximo": 159.0,
        "hijos": [
          {
            "id": 26,
            "nombre": "Bike Racks",
            "nivel": "SUBCATEGORIA",
            "productosEnVenta": 1,
            "precioMinimo": 120.0,
            "precioMaximo": 120.0,
            "hijos": [
              { "id": 118, "nombre": "Hitch Rack - 4-Bike", "nivel": "MODELO", "productosEnVenta": 1, "precioMinimo": 120.0, "precioMaximo": 120.0,
                "hijos": [
                  { "id": 876, "nombre": "Hitch Rack - 4-Bike", "nivel": "PRODUCTO", "productosEnVenta": 1, "precioMinimo": 120.0, "precioMaximo": 120.0, "hijos": [] }
                ]
              }
            ]
          }
        ]
      }
    ]
  },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/catalogo/arbol
```

### `GET /api/v1/catalogo/categorias/{id}`

- **Auth:** `[Authorize]`
- **Resumen:** la rama del árbol de una sola categoría.
- **Necesidad:** cargar solo la categoría que el cliente abrió.

**Request:** `id` (ruta, int): 1 Bikes, 2 Components, 3 Clothing, 4 Accessories.

**Respuesta:** `Response<NodoCatalogoDto>` con `nivel: "CATEGORIA"`, igual que un elemento de `hijos` del árbol.

**Errores:** 404 `CATEGORIA_NO_ENCONTRADA`.

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/catalogo/categorias/1
```

### `GET /api/v1/catalogo/productos/{id}`

- **Auth:** `[Authorize]`
- **Resumen:** ficha de un producto con la descripción en el idioma pedido. Si no hay traducción, la entrega en inglés y lo indica.
- **Necesidad:** mostrar el producto a clientes de distintos países.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `id` | ruta | int | Sí | |
| `idioma` | query | string(2–6) | No | Código de `Production.Culture`: `en`, `es`, `fr`, `ar`, `he`, `th`, `zh-cht`. No distingue mayúsculas. Por defecto `en` |

**Respuesta:** `Response<ProductoCatalogoResponseDto>`.

| Campo | Significado |
|---|---|
| `estado` | `EN_VENTA`, `FUERA_DE_VENTA` o `DESCONTINUADO` |
| `precio` | `null` en los componentes: solo los productos terminados tienen precio |
| `descripcion` | La del modelo del producto. `null` si no tiene modelo (componentes) |
| `idiomaSolicitado` | El idioma pedido, normalizado |
| `idiomaEntregado` | El idioma en que vino la descripción. `null` si no hay descripción |
| `usoRespaldo` | `true` si no había texto en el idioma pedido y se entregó en inglés |

El `message` del envelope también lo dice:

| Caso | `message` |
|---|---|
| Hay texto en el idioma pedido | `Descripción en el idioma solicitado.` |
| Se usó el respaldo | `No hay descripción en 'es': se entrega en inglés.` |
| No hay descripción en ningún idioma | `El producto no tiene descripción en ningún idioma.` |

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
    "descripcion": "Top-of-the-line competition mountain bike. Performance-enhancing options include the innovative HL Frame, super-smooth front suspension, and traction for all terrain.",
    "idiomaSolicitado": "es",
    "idiomaEntregado": "en",
    "usoRespaldo": true
  },
  "message": "No hay descripción en 'es': se entrega en inglés.",
  "correlationId": "…",
  "timestamp": "…"
}
```

**Errores**

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | `idioma` con menos de 2 o más de 6 caracteres. Detalle en `errors.idioma` |
| 404 | `IDIOMA_NO_ENCONTRADO` | El idioma no existe en `Production.Culture` |
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |

```bash
curl -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/v1/catalogo/productos/771?idioma=fr"
```

### `GET /api/v1/catalogo/idiomas`

- **Auth:** `[Authorize]`
- **Resumen:** idiomas disponibles y cuántos modelos tienen descripción en cada uno, comparado con inglés.
- **Necesidad:** saber qué idiomas ofrecer y cuáles faltan por traducir.

**Request:** sin parámetros.

**Respuesta:** `Response<List<CoberturaIdiomaDto>>`, de más a menos traducido. `totalModelos` son los modelos con
descripción en inglés, el idioma base.

```json
{
  "success": true,
  "result": [
    { "idioma": "ar", "nombre": "Arabic", "modelosTraducidos": 127, "totalModelos": 127, "porcentaje": 100.0 },
    { "idioma": "en", "nombre": "English", "modelosTraducidos": 127, "totalModelos": 127, "porcentaje": 100.0 },
    { "idioma": "fr", "nombre": "French", "modelosTraducidos": 127, "totalModelos": 127, "porcentaje": 100.0 },
    { "idioma": "he", "nombre": "Hebrew", "modelosTraducidos": 127, "totalModelos": 127, "porcentaje": 100.0 },
    { "idioma": "th", "nombre": "Thai", "modelosTraducidos": 127, "totalModelos": 127, "porcentaje": 100.0 },
    { "idioma": "zh-cht", "nombre": "Chinese", "modelosTraducidos": 127, "totalModelos": 127, "porcentaje": 100.0 },
    { "idioma": "es", "nombre": "Spanish", "modelosTraducidos": 0, "totalModelos": 127, "porcentaje": 0.0 }
  ],
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/catalogo/idiomas
```
