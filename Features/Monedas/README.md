# Monedas

Da la tasa de cambio desde el dólar, que es la moneda de todos los precios de AdventureWorks, hacia otra moneda en una
fecha. Si ese día no hay tasa, usa la más reciente anterior y lo indica con `esTasaAnterior`. Precios la usa para
convertir precios.

Es parte del [requerimiento del catálogo internacional](../../docs/project/requirements/catalogo-internacional.md).

## Endpoints

Detalle en [docs/api/Monedas.md](../../docs/api/Monedas.md).

- `GET /api/v1/monedas`: monedas en las que se puede cotizar, con su tasa más reciente.
- `GET /api/v1/monedas/{codigo}/tasa?fecha=`: tasa de esa moneda en esa fecha, o la anterior más reciente.

```bash
TOKEN=$(bash scripts/token.sh)
curl -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/v1/monedas/DEM/tasa?fecha=2012-03-01"
```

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

## Errores

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | Fecha inválida o fuera de 1753-01-01 a 9999-12-30 |
| 404 | `MONEDA_NO_ENCONTRADA` | El código no existe en `Sales.Currency` |
| 422 | `TASA_NO_DISPONIBLE` | La moneda existe pero no tiene tasa ese día ni antes |

## Cómo funciona

Usé el patrón **Strategy**. El dólar no necesita consultar nada (su tasa es 1) y las demás monedas se buscan en
`Sales.CurrencyRate`. En vez de un `if (moneda == "USD")`, cada forma de obtener la tasa es una clase que implementa
`IEstrategiaTasa` con dos métodos: `Aplica(moneda)` y `Obtener(moneda, fecha)`.

- `EstrategiaTasaBase`: el dólar, tasa 1.
- `EstrategiaTasaHistorica`: las demás, con la tasa del día o la anterior.

`MonedaService` recibe las dos estrategias y usa la primera que acepte la moneda. Para agregar otra forma de obtener
tasas basta con crear la clase y registrarla en `MonedasExtensions`; `MonedaService` no cambia.

Datos: `Sales.CurrencyRate` tiene tasas desde USD hacia 13 monedas, del 2011-05-31 al 2014-05-31. DEM y FRF terminan
el 2011-11-30.
