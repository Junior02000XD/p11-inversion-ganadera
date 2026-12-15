// Cola de avances sin señal (RNF-04). Cada avance se guarda primero en el celular (IndexedDB), con un id que se crea
// acá, y recién después se envía. Si se corta en el medio se vuelve a enviar: la API reconoce el id y no lo duplica.

import { api, ErrorApi, formulario, hayToken } from './api'
import { leerUsuario } from './sesion'

const BASE = 'p11'
const TABLA = 'avances'
const CLAVE_PROYECTOS = 'p11.proyectosEnEjecucion'

const abrirBase = () =>
  new Promise((bien, mal) => {
    const pedido = indexedDB.open(BASE, 1)
    pedido.onupgradeneeded = () => pedido.result.createObjectStore(TABLA, { keyPath: 'id' })
    pedido.onsuccess = () => bien(pedido.result)
    pedido.onerror = () => mal(pedido.error)
  })

async function operar(modo, accion) {
  const base = await abrirBase()
  return new Promise((bien, mal) => {
    const transaccion = base.transaction(TABLA, modo)
    const pedido = accion(transaccion.objectStore(TABLA))
    transaccion.oncomplete = () => {
      base.close()
      bien(pedido.result)
    }
    transaccion.onerror = () => mal(transaccion.error)
  })
}

const avisarCambioDeCola = () => window.dispatchEvent(new Event('cola-avances'))

/** Los avances de un usuario guardados en este equipo, del más nuevo al más viejo. */
export async function listarCola(usuarioId) {
  const todos = await operar('readonly', (t) => t.getAll())
  return todos.filter((a) => a.usuarioId === usuarioId).sort((a, b) => b.datos.fechaMedicion.localeCompare(a.datos.fechaMedicion))
}

/** Guarda el avance en el equipo y trata de enviarlo. Devuelve cómo quedó. */
export async function encolarAvance(usuarioId, proyecto, datos, foto) {
  const avance = { id: crypto.randomUUID(), usuarioId, proyectoId: proyecto.id, proyecto: proyecto.nombre, datos, foto, estado: 'Pendiente', error: '' }
  await operar('readwrite', (t) => t.put(avance))
  avisarCambioDeCola()
  await sincronizar(usuarioId)
  return (await listarCola(usuarioId)).find((a) => a.id === avance.id)
}

export async function descartarDeLaCola(id) {
  await operar('readwrite', (t) => t.delete(id))
  avisarCambioDeCola()
}

let enCurso = null

/** Envía lo pendiente, de a uno. Si ya hay un envío en curso espera a ese: dos a la vez no tienen sentido. */
export function sincronizar(usuarioId) {
  enCurso ??= enviarPendientes(usuarioId).finally(() => {
    enCurso = null
    avisarCambioDeCola()
  })
  return enCurso
}

async function enviarPendientes(usuarioId) {
  if (!navigator.onLine || !hayToken()) return
  for (const avance of await listarCola(usuarioId)) {
    if (avance.estado === 'Enviado') continue
    try {
      const guardado = await api(`/avances/${avance.proyectoId}`, { form: formulario({ id: avance.id, ...avance.datos, foto: avance.foto }) })
      // La foto ya está en el servidor: se libera el espacio del celular.
      await operar('readwrite', (t) => t.put({ ...avance, foto: null, estado: 'Enviado', error: '', resultado: guardado.estado, motivo: guardado.motivoObservacion }))
    } catch (err) {
      if (err instanceof ErrorApi && (err.status === 0 || err.status === 401)) return // sin señal o sesión vencida: queda pendiente
      const detalle = Object.values(err.campos ?? {}).flat().join(' ') || err.message
      await operar('readwrite', (t) => t.put({ ...avance, estado: 'Rechazado', error: detalle }))
    }
  }
}

/** Los proyectos en ejecución se recuerdan en el equipo, para poder elegirlos sin señal. */
export async function proyectosEnEjecucion() {
  try {
    const lista = await api('/avances/proyectos')
    localStorage.setItem(CLAVE_PROYECTOS, JSON.stringify(lista))
    return lista
  } catch (err) {
    if (err instanceof ErrorApi && err.status !== 0 && err.status !== 401) throw err
    return JSON.parse(localStorage.getItem(CLAVE_PROYECTOS) ?? '[]')
  }
}

/** Al volver la señal se envía solo. */
export function iniciarSincronizacion() {
  window.addEventListener('online', () => {
    const usuario = leerUsuario()
    if (usuario) sincronizar(usuario.id)
  })
}
