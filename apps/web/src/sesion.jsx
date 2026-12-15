import { createContext, useCallback, useContext, useEffect, useState } from 'react'
import { api, borrarToken, ErrorApi, guardarToken, hayToken } from './api'

// La sesión se comparte con toda la app: { usuario, cargando, entrar, salir, refrescarUsuario }.
const Contexto = createContext(null)

// El último usuario se recuerda en el equipo: sin señal, el productor puede abrir la app y registrar avances (RNF-04).
// No da acceso a nada más: cada pedido a la API sigue necesitando el token.
const CLAVE_USUARIO = 'p11.usuario'
const guardarUsuario = (usuario) => {
  try {
    localStorage.setItem(CLAVE_USUARIO, JSON.stringify(usuario))
  } catch {
    // almacenamiento bloqueado: solo se pierde el uso sin señal
  }
}
const borrarUsuario = () => {
  try {
    localStorage.removeItem(CLAVE_USUARIO)
  } catch {
    // almacenamiento bloqueado: solo se pierde el uso sin señal
  }
}
export const leerUsuario = () => {
  try {
    return JSON.parse(localStorage.getItem(CLAVE_USUARIO))
  } catch {
    return null
  }
}

export function ProveedorSesion({ children }) {
  const [usuario, setUsuario] = useState(null)
  const [cargando, setCargando] = useState(true)

  const refrescarUsuario = useCallback(async () => {
    try {
      const actual = await api('/auth/yo')
      setUsuario(actual)
      guardarUsuario(actual)
    } catch (err) {
      if (err instanceof ErrorApi && err.status === 0) {
        setUsuario(leerUsuario())
        return
      }
      borrarToken()
      setUsuario(null)
    } finally {
      setCargando(false)
    }
  }, [])

  useEffect(() => {
    if (hayToken()) refrescarUsuario()
    else {
      if (!navigator.onLine) setUsuario(leerUsuario())
      setCargando(false)
    }
  }, [refrescarUsuario])

  const entrar = (token, usuarioNuevo) => {
    guardarToken(token)
    setUsuario(usuarioNuevo)
    guardarUsuario(usuarioNuevo)
  }
  const salir = () => {
    borrarToken()
    setUsuario(null)
    borrarUsuario()
  }

  return <Contexto.Provider value={{ usuario, cargando, entrar, salir, refrescarUsuario }}>{children}</Contexto.Provider>
}

export function useSesion() {
  const s = useContext(Contexto)
  if (!s) throw new Error('useSesion fuera de ProveedorSesion')
  return s
}
