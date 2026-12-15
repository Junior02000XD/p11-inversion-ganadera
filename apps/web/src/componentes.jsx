import { useCallback, useEffect, useState } from 'react'
import { ESTILOS, aplicarEstilo, estiloGuardado } from './estilo'
import { Link, Navigate, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { casosDe, rutaInicial } from './casosDeUso'
import { ADMINISTRADOR } from './roles'
import { useSesion } from './sesion'
import { abrirArchivo, api, mensajeDe } from './api'
import { achicarFoto } from './fotos'

/** Mensaje de error, de éxito o informativo. Si no hay texto, no muestra nada. */
export function Aviso({ tipo = 'error', children }) {
  if (!children) return null
  return (
    <div className={`aviso aviso-${tipo}`} role={tipo === 'error' ? 'alert' : 'status'}>
      <span className="aviso-icono" aria-hidden>
        {tipo === 'ok' ? '✓' : '!'}
      </span>
      <span>{children}</span>
    </div>
  )
}

/** Etiqueta + control de formulario, con texto de ayuda y errores de validación opcionales. */
export function Campo({ etiqueta, error, children, ayuda }) {
  return (
    <label className={`campo${error?.length ? ' campo-error' : ''}`}>
      <span className="campo-etiqueta">{etiqueta}</span>
      {children}
      {ayuda && <span className="campo-ayuda">{ayuda}</span>}
      {error?.map((e) => (
        <span key={e} className="campo-msj">
          {e}
        </span>
      ))}
    </label>
  )
}

export function Tarjeta({ titulo, subtitulo, children, ancha, id }) {
  return (
    <section id={id} className={`tarjeta${ancha ? ' tarjeta-ancha' : ''}`}>
      <h1>{titulo}</h1>
      {subtitulo && <p className="subtitulo">{subtitulo}</p>}
      {children}
    </section>
  )
}

/**
 * Protege rutas: sin sesión va al login; con un rol que no está asociado al caso de uso, a su primera
 * pestaña (RF-06). El Administrador está asociado a todos los casos de uso, así que siempre pasa.
 */
export function RequiereSesion({ roles }) {
  const { usuario, cargando } = useSesion()
  if (cargando) return <p className="cargando">Cargando…</p>
  if (!usuario) return <Navigate to="/ingresar" replace />
  if (roles && usuario.rol !== ADMINISTRADOR && !roles.includes(usuario.rol)) return <Navigate to={rutaInicial(usuario.rol)} replace />
  return <Outlet />
}

/** Lleva a la primera pestaña del rol (después de iniciar sesión, o ante una ruta desconocida). */
export function IrAlInicio() {
  const { usuario, cargando } = useSesion()
  if (cargando) return <p className="cargando">Cargando…</p>
  return <Navigate to={usuario ? rutaInicial(usuario.rol) : '/ingresar'} replace />
}

/**
 * Un caso de uso con varios actores muestra a cada uno su parte (p. ej. en «Liquidar proyecto» el
 * productor carga la venta, el analista aprueba y el inversionista da conformidad).
 * `vistas` = [{ roles, etiqueta, elemento, admin? }]. El Administrador ve un selector «Ver como» con
 * todas las vistas que puede operar (`admin: false` = la vista es de la propia cuenta, no aplica).
 */
export function VistaPorRol({ vistas }) {
  const { usuario } = useSesion()
  const deAdmin = vistas.filter((v) => v.admin !== false)
  const [elegida, setElegida] = useState(0)
  if (!usuario) return null

  if (usuario.rol !== ADMINISTRADOR) {
    const vista = vistas.find((v) => v.roles.includes(usuario.rol))
    return vista ? vista.elemento : null
  }
  if (deAdmin.length === 1) return deAdmin[0].elemento
  const actual = deAdmin[Math.min(elegida, deAdmin.length - 1)]
  return (
    <div className="vista-por-rol">
      <div className="ver-como" role="tablist" aria-label="Ver como">
        <span>Ver como</span>
        {deAdmin.map((v, i) => (
          <button key={v.etiqueta} type="button" role="tab" aria-selected={actual === v} className={actual === v ? 'activo' : ''} onClick={() => setElegida(i)}>
            {v.etiqueta}
          </button>
        ))}
      </div>
      {actual.elemento}
    </div>
  )
}

/** Lista de dos columnas: etiqueta a la izquierda, valor a la derecha. `filas` es [[etiqueta, valor], ...]. */
export function Datos({ filas, total }) {
  return (
    <dl className="datos">
      {filas.map(([etiqueta, valor]) => (
        <div key={etiqueta}>
          <dt>{etiqueta}</dt>
          <dd>{valor}</dd>
        </div>
      ))}
      {total && (
        <div className="datos-total">
          <dt>{total[0]}</dt>
          <dd>{total[1]}</dd>
        </div>
      )}
    </dl>
  )
}

/** Barra de avance, de 0 a 100. `marca` dibuja una raya (p. ej. el mínimo de la ronda). */
export function Progreso({ porcentaje, marca }) {
  return (
    <div className="progreso" role="progressbar" aria-valuenow={Math.round(porcentaje)} aria-valuemin={0} aria-valuemax={100}>
      <div style={{ width: `${Math.min(porcentaje, 100)}%` }} />
      {marca !== undefined && <span className="progreso-marca" style={{ left: `${Math.min(marca, 100)}%` }} title="Mínimo para arrancar" />}
    </div>
  )
}

/** Selector de archivo con el nombre del elegido. Avisa al padre con `alElegir(archivo)`. */
export function Archivo({ texto, accept = 'image/jpeg,image/png,application/pdf', alElegir, capture }) {
  const [nombre, setNombre] = useState('')
  return (
    <div className={`archivo${nombre ? ' archivo-cargado' : ''}`}>
      <input
        type="file"
        accept={accept}
        capture={capture}
        onChange={async (e) => {
          const original = e.target.files?.[0]
          alElegir?.(undefined)
          setNombre(original ? 'Preparando el archivo…' : '')
          const archivo = await achicarFoto(original)
          setNombre(archivo?.name ?? '')
          alElegir?.(archivo)
        }}
      />
      <span>{nombre || texto}</span>
    </div>
  )
}

/** Aviso en la barra cuando no hay señal (RNF-04). */
function SinSenal() {
  const [enLinea, setEnLinea] = useState(navigator.onLine)
  useEffect(() => {
    const actualizar = () => setEnLinea(navigator.onLine)
    window.addEventListener('online', actualizar)
    window.addEventListener('offline', actualizar)
    return () => {
      window.removeEventListener('online', actualizar)
      window.removeEventListener('offline', actualizar)
    }
  }, [])
  return enLinea ? null : <span className="sin-senal">Sin señal</span>
}

/** Cambia entre los dos estilos rústicos (Pampa verde y Cuero y madera). */
function SelectorEstilo() {
  const [estilo, setEstilo] = useState(estiloGuardado)
  const elegir = (id) => {
    aplicarEstilo(id)
    setEstilo(id)
  }
  return (
    <div className="selector-estilo" role="group" aria-label="Estilo de la página">
      {ESTILOS.map((e) => (
        <button key={e.id} type="button" aria-pressed={estilo === e.id} onClick={() => elegir(e.id)}>
          {e.nombre}
        </button>
      ))}
    </div>
  )
}

export function Marco() {
  const { usuario, salir } = useSesion()
  const navegar = useNavigate()
  const { pathname } = useLocation()
  const [menuAbierto, setMenuAbierto] = useState(false)
  const [rutaVista, setRutaVista] = useState(pathname)
  // En celular el menú se pliega solo al cambiar de pantalla.
  if (rutaVista !== pathname) {
    setRutaVista(pathname)
    setMenuAbierto(false)
  }
  const casos = usuario ? casosDe(usuario.rol) : []

  return (
    <div className={`marco${usuario ? ' marco-con-menu' : ''}`}>
      <header className="barra">
        <div className="barra-fila">
          {usuario && (
            <button type="button" className="boton-menu" aria-expanded={menuAbierto} aria-controls="menu-casos" onClick={() => setMenuAbierto(!menuAbierto)}>
              <span aria-hidden>☰</span> Menú
            </button>
          )}
          <Link to={usuario ? rutaInicial(usuario.rol) : '/ingresar'} className="marca">
            <img className="marca-logo" src="/logo.svg" alt="" width="34" height="34" />
            Bovium
          </Link>
          <div className="barra-usuario">
            <SinSenal />
            <SelectorEstilo />
            {usuario && <span className="barra-rol">{usuario.rol}</span>}
            {usuario && (
              <button
                className="boton-texto"
                onClick={() => {
                  salir()
                  navegar('/ingresar')
                }}
              >
                Salir
              </button>
            )}
          </div>
        </div>
      </header>
      <div className="cuerpo">
        {usuario && (
          <nav id="menu-casos" className={`menu-lateral${menuAbierto ? ' abierto' : ''}`} aria-label="Casos de uso">
            <p className="menu-titulo">Casos de uso</p>
            {casos.map((c) => (
              <NavLink key={c.id} to={c.ruta}>
                {c.nombre}
              </NavLink>
            ))}
          </nav>
        )}
        <main className="contenido">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

/**
 * Cuenta regresiva hasta `hasta` (fecha ISO): muestra mm:ss y una barra. Avisa con `alVencer()` al llegar a cero.
 * La usan el contrato y el pago, porque la reserva del cupo dura unos minutos (RF-13). `desde` es cuándo se reservó: de ahí sale la barra.
 */
export function CuentaRegresiva({ desde, hasta, alVencer }) {
  const restantes = () => Math.max(0, Math.floor((new Date(hasta) - Date.now()) / 1000))
  const [segundos, setSegundos] = useState(restantes)

  // Un tic por segundo; se reinicia si cambia la hora límite.
  useEffect(() => {
    const reloj = setInterval(() => setSegundos(restantes()), 1000)
    return () => clearInterval(reloj)
  }, [hasta])

  // Avisa una sola vez, cuando llega a cero.
  const vencida = segundos === 0
  useEffect(() => {
    if (vencida) alVencer?.()
  }, [vencida])

  const mm = String(Math.floor(segundos / 60)).padStart(2, '0')
  const ss = String(segundos % 60).padStart(2, '0')
  return (
    <div>
      <span className="tenue">
        Tiempo restante de la reserva: <strong>{mm}:{ss}</strong>
      </span>
      <Progreso porcentaje={(segundos / Math.max(1, (new Date(hasta) - new Date(desde)) / 1000)) * 100} />
    </div>
  )
}

/** Pide datos a la API al abrir la pantalla: { datos, error, recargar }. Las pantallas de los Sprints 1 y 2 lo hacen a mano, con useEffect y api(). */
export function useDatos(ruta) {
  const [datos, setDatos] = useState(null)
  const [error, setError] = useState('')
  const recargar = useCallback(
    () =>
      api(ruta)
        .then((d) => {
          setDatos(d)
          setError('')
          return d
        })
        .catch((err) => setError(mensajeDe(err))),
    [ruta],
  )
  useEffect(() => {
    recargar()
  }, [recargar])
  return { datos, error, recargar }
}

/** Mientras llegan los datos: «Cargando…» o el error. */
export function Cargando({ titulo, error }) {
  return <Tarjeta titulo={titulo}>{error ? <Aviso>{error}</Aviso> : <p className="cargando">Cargando…</p>}</Tarjeta>
}

/** Texto para una lista vacía: qué falta para que aparezca algo. */
export function Vacio({ children }) {
  return <p className="vacio">{children}</p>
}

/** Cifras destacadas: `items` es [[etiqueta, valor, tono?]]; tono 'ok' | 'peligro'. */
export function Cifras({ items }) {
  return (
    <div className="cifras">
      {items.map(([etiqueta, valor, tono]) => (
        <div key={etiqueta} className={`cifra${tono ? ` cifra-${tono}` : ''}`}>
          <span>{etiqueta}</span>
          <strong>{valor}</strong>
        </div>
      ))}
    </div>
  )
}

/** Botón que abre un documento protegido del expediente. */
export function VerDocumento({ id, texto = 'Ver documento' }) {
  const [error, setError] = useState('')
  if (!id) return null
  return (
    <>
      <button
        type="button"
        className="boton-texto"
        onClick={() =>
          abrirArchivo(`/expedientes/documentos/${id}`)
            .then(() => setError(''))
            .catch((err) => setError(mensajeDe(err)))
        }
      >
        {texto}
      </button>
      {error && <span className="campo-msj">{error}</span>}
    </>
  )
}

/** Los pasos de un proceso, con el actual marcado. `pasos` son textos y `actual` el índice. */
export function Recorrido({ pasos, actual }) {
  return (
    <ol className="recorrido">
      {pasos.map((p, i) => (
        <li key={p} className={i < actual ? 'hecho' : i === actual ? 'actual' : ''} aria-current={i === actual ? 'step' : undefined}>
          <span>{p}</span>
        </li>
      ))}
    </ol>
  )
}

/**
 * Estado de un formulario: valores, errores por campo de la API y envío. Las pantallas de los Sprints 1 y 2 lo hacen a mano, con useState.
 * `enviar(accion)` corre la acción y muestra los errores; devuelve true si salió bien.
 */
export function useFormulario(inicial) {
  const [valores, setValores] = useState(inicial)
  const [campos, setCampos] = useState({})
  const [aviso, setAviso] = useState(null)
  const [enviando, setEnviando] = useState(false)
  const pascal = (c) => c.charAt(0).toUpperCase() + c.slice(1)

  const cambiar = (clave, valor) => {
    setValores((v) => ({ ...v, [clave]: valor }))
    setCampos(({ [pascal(clave)]: _, ...resto }) => resto)
  }
  return {
    valores,
    cambiar,
    aviso,
    setAviso,
    enviando,
    error: (clave) => campos[pascal(clave)],
    /** Props para un <input>, <select> o <textarea>. */
    campo: (clave) => ({ value: valores[clave] ?? '', onChange: (e) => cambiar(clave, e.target.value) }),
    limpiar: () => setValores(inicial),
    async enviar(accion, mensajeOk) {
      setEnviando(true)
      setAviso(null)
      setCampos({})
      try {
        const r = await accion()
        if (mensajeOk) setAviso({ tipo: 'ok', texto: mensajeOk })
        return r ?? true
      } catch (err) {
        setCampos(err.campos ?? {})
        setAviso({ tipo: 'error', texto: mensajeDe(err) })
        return false
      } finally {
        setEnviando(false)
      }
    },
  }
}

/** El aviso de un formulario (`useFormulario`). */
export function AvisoFormulario({ f }) {
  return f.aviso ? <Aviso tipo={f.aviso.tipo}>{f.aviso.texto}</Aviso> : null
}
