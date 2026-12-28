#!/bin/bash
# Crea un token JWT para probar la API con curl. Uso:
#   export JWT_SECRET_KEY='la misma clave que usa la API'
#   TOKEN=$(bash scripts/token.sh)
# La clave no se escribe aquí: si falta la variable, el script se detiene y avisa.
CLAVE="${JWT_SECRET_KEY:?Falta la variable JWT_SECRET_KEY}"
b64() { openssl base64 -A | tr '+/' '-_' | tr -d '='; }
CABECERA=$(printf '{"alg":"HS256","typ":"JWT"}' | b64)
DATOS=$(printf '{"id_user":1,"id_role":1,"id_app":0,"email":"prueba@local.test","username":"prueba","role":"prueba","name":"Prueba","name_and_user":"Prueba","correlation_id":"local","iss":"optiplant","aud":"optiplant","exp":%s}' "$(($(date +%s) + 28800))" | b64)
FIRMA=$(printf '%s.%s' "$CABECERA" "$DATOS" | openssl dgst -sha256 -hmac "$CLAVE" -binary | b64)
echo "$CABECERA.$DATOS.$FIRMA"
