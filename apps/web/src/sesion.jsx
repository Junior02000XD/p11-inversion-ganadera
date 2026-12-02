import { createContext, useCallback, useContext, useEffect, useState } from 'react'
import { api, ErrorApi, guardarToken, hayToken } from './api'

// La sesión se comparte con toda la app: { usuario, cargando, entrar, salir, refrescar }.
const Contexto = createContext(null)

// El último usuario se recuerda en el equipo: sin señal, el productor puede abrir la app y registrar avances (RNF-04).
// No da acceso a nada más: cada pedido a la API sigue necesitando el token.
const CLAVE_USUARIO = 'p11.usuario'
const recordar = (u) => {
  try {
    if (u) localStorage.setItem(CLAVE_USUARIO, JSON.stringify(u))
    else localStorage.removeItem(CLAVE_USUARIO)
  } catch {
    // almacenamiento bloqueado: solo se pierde el uso sin señal
  }
}
const recordado = () => {
  try {
    return JSON.parse(localStorage.getItem(CLAVE_USUARIO))
  } catch {
    return null
  }
}

export function ProveedorSesion({ children }) {
  const [usuario, setUsuario] = useState(null)
  const [cargando, setCargando] = useState(true)

  const refrescar = useCallback(async () => {
    try {
      const actual = await api('/auth/yo')
      setUsuario(actual)
      recordar(actual)
    } catch (err) {
      if (err instanceof ErrorApi && err.status === 0) {
        setUsuario(recordado())
        return
      }
      guardarToken(null)
      setUsuario(null)
    } finally {
      setCargando(false)
    }
  }, [])

  useEffect(() => {
    if (hayToken()) refrescar()
    else {
      if (!navigator.onLine) setUsuario(recordado())
      setCargando(false)
    }
  }, [refrescar])

  const entrar = (token, u) => {
    guardarToken(token)
    setUsuario(u)
    recordar(u)
  }
  const salir = () => {
    guardarToken(null)
    setUsuario(null)
    recordar(null)
  }

  return <Contexto.Provider value={{ usuario, cargando, entrar, salir, refrescar }}>{children}</Contexto.Provider>
}

export function useSesion() {
  const s = useContext(Contexto)
  if (!s) throw new Error('useSesion fuera de ProveedorSesion')
  return s
}
