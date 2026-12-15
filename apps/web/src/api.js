// Cliente de la API: agrega el token y convierte las respuestas de error en mensajes legibles.
//
// Roles: 'Inversionista' | 'Productor' | 'Analista' | 'Administrador'
// Estados de verificación: 'Pendiente' | 'EnRevision' | 'Verificado' | 'Rechazado'
// El usuario actual (GET /auth/yo) llega como { id, nombre, correo, rol, estadoVerificacion, consintio }.

export class ErrorApi extends Error {
  /**
   * @param status código HTTP (0 si no hubo conexión)
   * @param mensaje texto para mostrar al usuario
   * @param datos cuerpo de la respuesta, para leer campos extra como `intentosRestantes`
   * @param campos errores de validación por campo (`errors` de ASP.NET Core)
   */
  constructor(status, mensaje, datos = {}, campos = {}) {
    super(mensaje)
    this.status = status
    this.datos = datos
    this.campos = campos
  }
}

// El token vive en sessionStorage: sobrevive a recargar la página, no a cerrar la pestaña.
// Si el navegador bloquea el almacenamiento, la sesión queda solo en memoria.
const CLAVE_TOKEN = 'p11.token'
let token = leerToken()

function leerToken() {
  try {
    return sessionStorage.getItem(CLAVE_TOKEN)
  } catch {
    return null
  }
}

export function guardarToken(nuevo) {
  token = nuevo
  try {
    sessionStorage.setItem(CLAVE_TOKEN, nuevo)
  } catch {
    // almacenamiento bloqueado: seguimos solo en memoria
  }
}

export function borrarToken() {
  token = null
  try {
    sessionStorage.removeItem(CLAVE_TOKEN)
  } catch {
    // almacenamiento bloqueado: seguimos solo en memoria
  }
}

export const hayToken = () => token !== null

const SIN_CONEXION = 'No pudimos conectar con el servidor. Revisa tu conexión e inténtalo de nuevo.'

async function pedir(ruta, init = {}) {
  const headers = new Headers(init.headers)
  if (token) headers.set('Authorization', `Bearer ${token}`)
  try {
    return await fetch(`/api${ruta}`, { ...init, headers })
  } catch {
    throw new ErrorApi(0, SIN_CONEXION)
  }
}

async function crearErrorApi(r, ruta) {
  const texto = await r.text().catch(() => '')
  // Si la API no responde, el proxy de Vite contesta 500 sin cuerpo: se trata igual que no tener señal.
  if ([502, 503, 504].includes(r.status) || (r.status === 500 && !texto)) return new ErrorApi(0, SIN_CONEXION)

  // Un 401 fuera del login significa que el token venció o es inválido.
  if (r.status === 401 && !ruta.startsWith('/auth/')) borrarToken()
  let datos = {}
  try {
    datos = JSON.parse(texto) ?? {}
  } catch {
    // el cuerpo no es JSON (por ejemplo, una página de error): se usa el mensaje genérico
  }
  const campos = datos.errors ?? {}
  const mensaje =
    datos.mensaje ??
    (Object.keys(campos).length > 0 ? 'Revisa los campos marcados.' : null) ??
    mensajeGenerico(r.status)
  return new ErrorApi(r.status, mensaje, datos, campos)
}

function mensajeGenerico(status) {
  if (status === 403) return 'Tu rol no tiene permiso para esta acción.'
  if (status === 404) return 'No encontramos lo que buscabas.'
  if (status >= 500) return 'Tuvimos un problema en el servidor. Inténtalo de nuevo en unos minutos.'
  return 'No se pudo completar la acción. Inténtalo de nuevo.'
}

/** Llama a la API. Con `cuerpo` envía JSON; con `form`, multipart (archivos). */
export async function api(ruta, opciones = {}) {
  const init = { method: opciones.metodo ?? 'GET' }
  if (opciones.form) {
    init.method = opciones.metodo ?? 'POST'
    init.body = opciones.form
  } else if (opciones.cuerpo !== undefined) {
    init.method = opciones.metodo ?? 'POST'
    init.headers = { 'Content-Type': 'application/json' }
    init.body = JSON.stringify(opciones.cuerpo)
  }

  const r = await pedir(ruta, init)
  if (!r.ok) throw await crearErrorApi(r, ruta)
  return r.status === 204 ? {} : await r.json()
}

/** Descarga un archivo protegido y lo abre en una pestaña nueva. */
export async function abrirArchivo(ruta) {
  const r = await pedir(ruta)
  if (!r.ok) throw await crearErrorApi(r, ruta)
  const url = URL.createObjectURL(await r.blob())
  window.open(url, '_blank', 'noopener')
  setTimeout(() => URL.revokeObjectURL(url), 60_000)
}

export const mensajeDe = (err) => (err instanceof ErrorApi ? err.message : 'Ocurrió un error inesperado.')

export const textoEstado = {
  Pendiente: 'Pendiente',
  EnRevision: 'En revisión',
  Verificado: 'Verificado',
  Rechazado: 'Rechazado',
}

// Estados del proyecto (EST-3), en el orden de su ciclo de vida.
export const textoEstadoProyecto = {
  Borrador: 'Borrador',
  EnRevision: 'En revisión técnica',
  Rechazado: 'Rechazado',
  EnFinanciamiento: 'En financiamiento',
  CerradoSinFondos: 'Cerrado sin fondos',
  EnCompraYTraslado: 'En compra y traslado',
  EnEjecucion: 'En ejecución',
  Vendido: 'Vendido',
  EnLiquidacion: 'En liquidación',
  Liquidado: 'Liquidado',
}

// Con centavos se muestran los dos dígitos (2.719,20); el espacio no deja cortar la línea entre «Bs» y el número.
export const formatoBs = (n) => `Bs\u00a0${n.toLocaleString('es-BO', { minimumFractionDigits: Number.isInteger(n) ? 0 : 2, maximumFractionDigits: 2 })}`
export const formatoFecha = (iso) => new Date(iso).toLocaleString('es-BO', { dateStyle: 'short', timeStyle: 'short', hour12: false })
export const formatoHora = (iso) => new Date(iso).toLocaleTimeString('es-BO', { hour: '2-digit', minute: '2-digit', hour12: false })

export const textoLinea = (linea) => (linea === 'Lecheria' ? 'Lechería' : 'Engorde')

// Estados de una inversión (RF-13 a RF-16): 'Reservada' | 'Firmada' | 'Pagada' | 'Vencida' | 'Rechazada'
export const textoEstadoInversion = {
  Reservada: 'Cupo reservado',
  Firmada: 'Contrato firmado',
  Pagada: 'Pagada',
  Vencida: 'Reserva vencida',
  Rechazada: 'Pago rechazado',
  Devuelta: 'Aporte devuelto',
  Liquidada: 'Liquidada y cobrada',
}

export const textoEstadoRonda = { Abierta: 'Abierta', Financiada: 'Financiada', SinFondos: 'Sin fondos' }
export const textoEstadoAvance = { Aceptado: 'Aceptado', Observado: 'Observado', Validado: 'Validado', Descartado: 'Descartado' }
export const textoEstadoIncidencia = { Reportada: 'Reportada', InformeSolicitado: 'Falta un informe', Validada: 'Validada', Descartada: 'Descartada' }
export const textoEstadoReclamo = { Presentado: 'Presentado', Pagado: 'Pagado', Rechazado: 'Rechazado' }
export const textoEstadoLiquidacion = {
  Calculada: 'Calculada',
  Aprobada: 'Aprobada',
  EnReclamo: 'En reclamo',
  Firme: 'Firme',
  Pagada: 'Pagada',
  Reemplazada: 'Reemplazada',
}
export const textoEstadoPago = { Pendiente: 'Espera conformidad', Conforme: 'Conforme', EnReclamo: 'En reclamo', Fallido: 'Transferencia fallida', Pagado: 'Pagado' }
export const textoCategoria = {
  Alimentacion: 'Alimentación',
  Sanidad: 'Sanidad',
  ManoDeObra: 'Mano de obra',
  Transporte: 'Transporte',
  Seguro: 'Seguro',
  Otro: 'Otro',
}
export const textoMovimiento = {
  Aporte: 'Aporte',
  Venta: 'Venta',
  Indemnizacion: 'Indemnización',
  AnulacionGasto: 'Anulación de gasto',
  Devolucion: 'Devolución',
  CompraGanado: 'Compra de ganado',
  Gasto: 'Gasto',
  GastoIncidencia: 'Gasto por incidencia',
  AnulacionVenta: 'Anulación de venta',
  ComisionPlataforma: 'Comisión',
  PagoProductor: 'Pago al productor',
  PagoInversionista: 'Pago a inversionista',
}

export const formatoPct = (n) => `${Number(n).toLocaleString('es-BO', { maximumFractionDigits: 2 })} %`

export const formatoNumero = (n) => Number(n).toLocaleString('es-BO', { maximumFractionDigits: 2 })

/** Un día sin hora («2026-12-02») sin que cambie por la zona horaria. */
export const formatoDia = (dia) => (dia ? dia.split('-').reverse().join('/') : '—')

/** El día de hoy para un <input type="date">. */
export const hoy = () => new Date(Date.now() - new Date().getTimezoneOffset() * 60_000).toISOString().slice(0, 10)

/** Arma un formulario con archivos; lo vacío no se envía. */
export function formulario(datos) {
  const form = new FormData()
  for (const [clave, valor] of Object.entries(datos))
    if (valor !== undefined && valor !== null && valor !== '') form.append(clave, valor)
  return form
}
