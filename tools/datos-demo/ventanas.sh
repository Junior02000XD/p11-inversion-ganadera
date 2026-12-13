#!/usr/bin/env bash
# Abre una ventana de Brave por rol para presentar Bovium, más el correo (Mailpit).
# Cada rol usa un perfil propio: la web guarda el usuario en localStorage, que comparten todas las pestañas de un mismo perfil,
# así que con un solo perfil iniciar sesión como Carla cerraría la sesión de Marta. Cada rol tiene además su propio aspecto,
# para que el público sepa qué rol está viendo:
#   productor      Pampa claro      (marta.rojas)
#   analista       Cuero claro      (analista@p11.local)
#   inversionista  Pampa oscuro     (carla.mendez)
#   inversionista2 Pampa oscuro     (diego.flores)
#   admin          Cuero oscuro     (admin@p11.local)
#
#   ventanas.sh                 abre todas (la API y la web tienen que estar arriba: feria.sh)
#   ventanas.sh analista admin  abre solo esas
#   ventanas.sh cerrar          cierra solo estas ventanas
#   ventanas.sh borrar          cierra y borra los perfiles (la próxima vez se crean de cero)
# Las sesiones se pierden al cerrar una ventana (el token vive en sessionStorage): hay que volver a iniciar sesión.
set -euo pipefail
WEB=http://localhost:5173; CORREO=http://localhost:8025
PERFILES=${BOVIUM_PERFILES:-$HOME/.cache/bovium-defensa}
BRAVE=$(command -v brave-origin-stable || command -v brave-browser || command -v brave) || { echo "No encuentro Brave"; exit 1; }

declare -A ESTILO=([productor]=pampa [analista]=cuero [inversionista]=pampa [inversionista2]=pampa [admin]=cuero [correo]=pampa)
declare -A OSCURO=([productor]=no [analista]=no [inversionista]=si [inversionista2]=si [admin]=si [correo]=no)
TODOS=(productor analista inversionista inversionista2 admin correo)

# proceso principal de Brave de un perfil (los procesos hijos llevan --type=); se cierra con SIGTERM para que guarde todo
principal() { { pgrep -f -- "--user-data-dir=$PERFILES/$1( |\$)" || true; } | while read -r p; do c=$(tr '\0' ' ' 2>/dev/null <"/proc/$p/cmdline") || continue; grep -q -- '--type=' <<<"$c" || echo "$p"; done; }
cerrar_uno() { local p; p=$(principal "$1"); [ -z "$p" ] && return; kill $p 2>/dev/null || true; for _ in $(seq 20); do [ -z "$(principal "$1")" ] && return; sleep .25; done; }
cerrar() { for r in "${TODOS[@]}"; do cerrar_uno "$r"; done; }
abrir() { setsid nohup "$BRAVE" "$@" >/dev/null 2>&1 </dev/null & }
case "${1:-}" in
  cerrar) cerrar; echo "Ventanas cerradas."; exit ;;
  borrar) cerrar; sleep 1; rm -rf "$PERFILES"; echo "Perfiles borrados."; exit ;;
esac

curl -sf -o /dev/null "$WEB" || { echo "La web no responde en $WEB: corré primero tools/datos-demo/feria.sh"; exit 1; }

# Deja guardado el estilo del perfil (p11.estilo en localStorage) por el protocolo de depuración de Brave. Solo se usa
# la primera vez, cuando se crea el perfil; después Brave se cierra y se vuelve a abrir sin puerto de depuración.
fijar_estilo() {
  node - "$1" "$2" "$WEB" <<'EOF'
// Abre una pestaña propia en la web (la primera pestaña de un perfil nuevo puede quedar un rato en la página de inicio de
// Brave), espera a que cargue, guarda el estilo y la cierra. Hasta 40 s: el primer arranque de un perfil nuevo es lento.
const [puerto, estilo, web] = process.argv.slice(2)
const base = `http://127.0.0.1:${puerto}`, espera = (ms) => new Promise((r) => setTimeout(r, ms))
const fallar = () => { console.error('No pude fijar el estilo: elegilo a mano en la barra superior'); process.exit(0) }
let pestaña
for (let i = 0; i < 160 && !pestaña; i++) {
  try { pestaña = await (await fetch(`${base}/json/new?${web}`, { method: 'PUT' })).json() } catch { await espera(250) }
}
if (!pestaña) fallar()
const ws = new WebSocket(pestaña.webSocketDebuggerUrl)
await new Promise((ok) => (ws.onopen = ok))
let n = 0
const evaluar = (expression) => new Promise((ok) => {
  const id = ++n
  ws.addEventListener('message', function h(m) { const r = JSON.parse(m.data); if (r.id === id) { ws.removeEventListener('message', h); ok(r.result?.result?.value) } })
  ws.send(JSON.stringify({ id, method: 'Runtime.evaluate', params: { expression } }))
})
let cargada = false
for (let i = 0; i < 160 && !cargada; i++) { cargada = (await evaluar('location.origin')) === new URL(web).origin; if (!cargada) await espera(250) }
if (!cargada) fallar()
await evaluar(`localStorage.setItem('p11.estilo', '${estilo}')`)
ws.close()
await fetch(`${base}/json/close/${pestaña.id}`)
EOF
}

ROLES=("$@"); [ ${#ROLES[@]} -eq 0 ] && ROLES=("${TODOS[@]}")
puerto=9400
for r in "${ROLES[@]}"; do
  [ -n "${ESTILO[$r]:-}" ] || { echo "Rol desconocido: $r (son: ${TODOS[*]})"; exit 1; }
  dir=$PERFILES/$r; url=$WEB; [ "$r" = correo ] && url=$CORREO
  args=(--user-data-dir="$dir" --no-first-run --no-default-browser-check --new-window --class="bovium-$r")
  # el modo claro u oscuro se fuerza, porque si no la web sigue al escritorio
  if [ "${OSCURO[$r]}" = si ]; then args+=(--force-dark-mode --blink-settings=preferredColorScheme=0); else args+=(--blink-settings=preferredColorScheme=1); fi
  nuevo=no; [ -d "$dir" ] || nuevo=si
  # perfil nuevo: Brave Origin muestra su aviso de bienvenida y no carga la página hasta que se toca «Continuar»
  [ "$nuevo" = si ] && mkdir -p "$dir" && printf '%s' '{"brave":{"origin":{"free_tier_accepted":true}}}' >"$dir/Local State"
  if [ "$nuevo" = si ] && [ "$r" != correo ]; then
    abrir "${args[@]}" --remote-debugging-port=$((++puerto)) "$url"
    fijar_estilo "$puerto" "${ESTILO[$r]}"; sleep 6; cerrar_uno "$r"  # Brave pasa el localStorage a disco cada ~5 s
    # se vuelve a abrir abajo, ya sin puerto de depuración
    echo "Perfil $r creado: $([ "${ESTILO[$r]}" = cuero ] && echo Cuero || echo Pampa)$([ "${OSCURO[$r]}" = si ] && echo ', oscuro')"
  fi
  [ -n "$(principal "$r")" ] && { echo "La ventana $r ya está abierta"; continue; }
  abrir "${args[@]}" "$url"
done
echo "Listo. Cada ventana es un rol; para iniciar sesión: tools/datos-demo/README.md (cuentas)."
