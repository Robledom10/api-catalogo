# API de Monedas

Permite cotizar el catálogo en la moneda del cliente: dice en qué monedas se puede cotizar y cuál es la tasa de una
fecha, o la más reciente anterior cuando ese día no tiene tasa.

Implementación y patrón de diseño: [Features/Monedas/README.md](../../Features/Monedas/README.md).

## Endpoints

### `GET /api/v1/monedas`

- **Auth:** `[Authorize]`
- **Resumen:** lista las monedas en las que se puede cotizar y su tasa más reciente.
- **Necesidad:** saber qué monedas acepta el catálogo y qué tan reciente es su tasa.

**Request:** sin parámetros.

**Respuesta:** `Response<IReadOnlyList<MonedaResponseDto>>`

```json
{
  "success": true,
  "result": [
    { "codigo": "EUR", "nombre": "EURO", "tasa": 0.9962, "fechaTasa": "2014-05-31T00:00:00" },
    { "codigo": "USD", "nombre": "US Dollar", "tasa": 1, "fechaTasa": null }
  ],
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

`tasa` es el valor de 1 USD en esa moneda. USD tiene `fechaTasa: null` porque no necesita tasa.

**Errores:** solo los comunes (601 sin token o token inválido).

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/monedas
```

### `GET /api/v1/monedas/{codigo}/tasa`

- **Auth:** `[Authorize]`
- **Resumen:** da la tasa de una moneda en una fecha, o la más reciente anterior si ese día no hay.
- **Necesidad:** convertir un precio con la tasa vigente en la fecha de la cotización.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `codigo` | ruta | string(3) | Sí | Código ISO; no distingue mayúsculas (`eur` = `EUR`) |
| `fecha` | query | date | No | `yyyy-MM-dd`. Sin ella se usa el día actual del servidor de la API |

**Respuesta:** `Response<TasaCambioResponseDto>`

```json
{
  "success": true,
  "result": {
    "moneda": "DEM",
    "tasa": 2.1461,
    "fechaConsultada": "2012-03-01T00:00:00",
    "fechaTasa": "2011-11-30T00:00:00",
    "esTasaAnterior": true
  },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

| Campo | Significado |
|---|---|
| `fechaConsultada` | Día pedido |
| `fechaTasa` | Día de la tasa usada (`null` para USD) |
| `esTasaAnterior` | `true` si ese día no había tasa y se usó la más reciente anterior |

**Errores:** el código va en `errors._code`

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | `fecha` con formato inválido o fuera de 1753-01-01…9999-12-30 (el detalle va en `errors.fecha`) |
| 404 | `MONEDA_NO_ENCONTRADA` | La moneda no existe |
| 404 | - | `codigo` no tiene 3 caracteres |
| 422 | `TASA_NO_DISPONIBLE` | La moneda existe pero no tiene tasa ese día ni antes |
| 601 | - | Falta el token o no es válido |

```json
{
  "success": false,
  "message": "No hay tasa de cambio a 'EUR' en la fecha consultada ni antes.",
  "correlationId": "…",
  "timestamp": "…",
  "errors": { "_code": ["TASA_NO_DISPONIBLE"] }
}
```

```bash
curl -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/v1/monedas/EUR/tasa?fecha=2013-07-15"
```
