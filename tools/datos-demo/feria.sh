#!/usr/bin/env bash
# Levanta todo para mostrar Bovium: base, correo, API con la base P11Feria y web con modo sin conexión.
# La API corre en http://localhost:5080 (perfil http): la usan la web y la app Android por USB.
#   feria.sh            levanta (carga los datos si P11Feria no existe)
#   feria.sh recargar   borra P11Feria, la carga de cero y levanta (solo toca esa base)
#   feria.sh apagar     apaga la API y la web (los datos quedan)
set -euo pipefail
cd "$(dirname "$0")/../.."
BASE=P11Feria; CLAVE=Vaca.1234; REG=$PWD/apps/api/App_Data/feria; mkdir -p "$REG"
sql() { docker exec -i p11-sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -C -I -f 65001 -h -1 -W -S localhost -U sa -P "$MSSQL_SA_PASSWORD" "$@"' -- "$@"; }
ocupado() { ss -ltn "sport = :$1" | grep -q LISTEN; }
liberar() { if ocupado "$1"; then fuser -k "$1/tcp" >/dev/null 2>&1 || true; for _ in $(seq 20); do ocupado "$1" || return 0; sleep .5; done; echo "El puerto $1 sigue ocupado"; exit 1; fi; }

if [ "${1:-}" = apagar ]; then liberar 5080; liberar 7080; liberar 5173; echo "API y web apagadas."; exit; fi

docker compose up -d --wait
liberar 5080; liberar 7080; liberar 5173
[ "${1:-}" = recargar ] && sql -Q "IF DB_ID('$BASE') IS NOT NULL BEGIN ALTER DATABASE $BASE SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE $BASE END"
nueva=$(sql -Q "SET NOCOUNT ON; SELECT CASE WHEN DB_ID('$BASE') IS NULL THEN 'si' ELSE 'no' END" | tr -d '[:space:]')

clave=$(docker exec p11-sqlserver printenv MSSQL_SA_PASSWORD)
puerto=$(docker port p11-sqlserver 1433/tcp | head -1 | sed 's/.*://')
echo "Compilando y arrancando la API…"
dotnet build apps/api -v q --nologo >"$REG/compilar.log" 2>&1 || { tail -5 "$REG/compilar.log"; exit 1; }
# la semilla (admin, analista y los dos usuarios de prueba) usa la misma clave fácil que el resto de las cuentas de la demo
for i in 0 1 2 3; do export "Semilla__Usuarios__${i}__Contrasena=$CLAVE"; done
ConnectionStrings__Principal="Server=localhost,$puerto;Database=$BASE;User Id=sa;Password=$clave;TrustServerCertificate=True" \
  setsid nohup dotnet run --project apps/api --no-build --launch-profile http >"$REG/api.log" 2>&1 </dev/null &
for i in $(seq 90); do curl -sf -o /dev/null http://localhost:5080/openapi/v1.json && break; [ "$i" = 90 ] && { tail -5 "$REG/api.log"; exit 1; }; sleep 1; done

if [ "$nueva" = si ]; then
  echo "Cargando los datos de demostración…"
  CLAVE_DEMO=$CLAVE node tools/datos-demo/cargar-demo.mjs | tail -3
  sql -d "$BASE" < tools/datos-demo/fechas-demo.sql >"$REG/fechas.log" || { cat "$REG/fechas.log"; exit 1; }
fi

echo "Compilando y arrancando la web…"
(cd apps/web && { [ -d node_modules ] || npm install; } && npm run build) >"$REG/web.log" 2>&1 || { tail -5 "$REG/web.log"; exit 1; }
(cd apps/web && API_URL=http://localhost:5080 setsid nohup npx vite preview >>"$REG/web.log" 2>&1 </dev/null &) >/dev/null 2>&1 </dev/null
for i in $(seq 60); do curl -sf -o /dev/null http://localhost:5173 && break; [ "$i" = 60 ] && { tail -5 "$REG/web.log"; exit 1; }; sleep 1; done

if command -v adb >/dev/null && [ -n "$(adb devices | awk 'NR>1 && $2=="device"')" ]; then
  adb reverse tcp:5173 tcp:5173 >/dev/null && adb reverse tcp:5080 tcp:5080 >/dev/null \
    && echo "Celular por USB listo: la app Bovium o http://localhost:5173 en Chrome"
fi
echo "Web: http://localhost:5173 · Correos: http://localhost:8025 · Swagger: http://localhost:5080/swagger"
