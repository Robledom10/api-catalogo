# ADR: La base de datos queda fuera del stack de Swarm

- **Estado:** Aceptada
- **Fecha:** 2026-12-27
- **Decidido por:** Autor del proyecto
- **Etiquetas:** infraestructura, docker, swarm, base-de-datos

## Contexto

El stack `semillero` despliega la API en varias réplicas (3, y luego 5) y un Redis compartido. La base
AdventureWorks corre en un SQL Server instalado directamente en el PC de desarrollo, fuera de Docker.

Evalué si meter también la base de datos en el proyecto, como un servicio más del stack.

El reto pide "la cadena de conexión a SQL Server sin escribir contraseñas en el YAML", y la entrega es el lunes
2026-12-28 en la mañana.

## Decisión

La base de datos **queda fuera del stack**. Las réplicas de la API se conectan al SQL Server del PC con
`host.docker.internal,1433`. La cadena de conexión, con la contraseña, llega en el secret externo `catalogo_db`.

Motivo: la API no guarda estado (es stateless) y es lo que se escala. La base de datos sí guarda estado (es stateful),
no se replica como la API y, en producción, suele vivir en un servidor aparte o en un servicio administrado.

## Alternativas consideradas

- **Servicio `sqlserver` dentro del stack** (imagen `mcr.microsoft.com/mssql/server`). Se descartó por cinco razones:
  - Arranca vacío: habría que restaurar el `.bak` de AdventureWorks con un script de arranque.
  - Necesita un volumen para no perder los datos cada vez que Swarm recrea el contenedor.
  - Necesita otro script para leer la contraseña de `sa` desde un secret, porque la imagen la pide como variable de
    entorno.
  - Pide al menos 2 GB de memoria, que se suman a las 5 réplicas en Docker Desktop.
  - Son 2 o 3 horas más de trabajo antes de la entrega.
- **Subir el `.bak` al repositorio.** Se descartó porque pesa decenas de MB y no es código.

## Consecuencias

- Para desplegar el stack, el SQL Server del PC tiene que estar encendido y escuchando en el puerto 1433.
- La cadena de conexión del secret `catalogo_db` usa `Server=host.docker.internal,1433`. Ver
  [2026-12-27_swarm-en-docker-desktop.md](2026-12-27_swarm-en-docker-desktop.md).
- Matar o escalar réplicas de la API no afecta los datos.
- Dockerizar la base queda como ejercicio posterior a la entrega.

## Referencias

- [docker-stack.yml](../../docker-stack.yml)
- [2026-12-27_swarm-en-docker-desktop.md](2026-12-27_swarm-en-docker-desktop.md)
