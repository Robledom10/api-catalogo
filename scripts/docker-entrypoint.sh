#!/bin/sh
# Arranque del contenedor.
#
# Docker Swarm entrega cada secret como un ARCHIVO dentro de /run/secrets (no como variable de entorno).
# La API, en cambio, lee la configuración de variables de entorno. Este script hace el puente:
# por cada archivo de /run/secrets crea una variable con el mismo nombre y el contenido del archivo.
#
# Ejemplo: el archivo /run/secrets/JWT_SECRET_KEY se convierte en la variable JWT_SECRET_KEY.
# Así las contraseñas nunca aparecen en docker-stack.yml ni en la imagen.

set -e

if [ -d /run/secrets ]; then
    for archivo in /run/secrets/*; do
        # Si la carpeta está vacía, el * no se expande: se salta.
        if [ -f "$archivo" ]; then
            nombre=$(basename "$archivo")
            export "$nombre=$(cat "$archivo")"
        fi
    done
fi

# exec reemplaza este script por la API: así la API recibe las señales de Docker (por ejemplo, para apagarse).
exec dotnet semillero_catalogo_api.dll
