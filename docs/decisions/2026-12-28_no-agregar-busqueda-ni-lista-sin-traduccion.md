# ADR: No agregar búsqueda ni lista de productos sin traducción

- **Estado:** Aceptada
- **Fecha:** 2026-12-28
- **Decidido por:** Autor del proyecto
- **Etiquetas:** alcance, api, catálogo

## Contexto

El reto pide mínimo 20 endpoints que cumplan las 8 reglas de negocio, y la API ya tiene 21. Al revisar el enunciado
quedaron dos capacidades sin endpoint propio: buscar y filtrar productos, y listar los productos sin traducción por
idioma. Aparecen en la sección "Pistas para tu diseño", no en los criterios de aceptación.

## Decisión

No agregar esos dos endpoints en esta entrega. La API se queda con 21.

## Alternativas consideradas

- **Agregar los dos endpoints.** A favor: cubre todas las capacidades de las pistas. En contra: no son obligatorios, y
  suman código, pruebas y documentación.

## Consecuencias

- Para encontrar un producto hay que recorrer el árbol (`GET catalogo/arbol`), que llega hasta el producto.
- `GET catalogo/idiomas` dice cuántos modelos faltan por traducir en cada idioma, pero no cuáles.
- Si se necesitan después, van en `Features/Catalogo` sin cambiar los endpoints actuales.

## Referencias

- [Requerimiento: catálogo internacional](../project/requirements/catalogo-internacional.md)
- [docs/api/Catalogo.md](../api/Catalogo.md)
