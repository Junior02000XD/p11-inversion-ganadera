import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { mensajeDe, textoLinea } from '../../api'
import { proyectosEnEjecucion, registrarAvance } from '../../colaAvances'
import { Archivo, Aviso, Campo, Cargando, Tarjeta, Vacio } from '../../componentes'
import { useSesion } from '../../sesion'

/** RF-18: el productor registra el control del ganado con foto, fecha y ubicación; sin señal queda en el celular (RNF-04, mockup 08a). */
export default function Avance() {
  const navegar = useNavigate()
  const { usuario } = useSesion()
  const [proyectos, setProyectos] = useState(null)
  const [proyectoId, setProyectoId] = useState('')
  const [cabezas, setCabezas] = useState('')
  const [medida, setMedida] = useState('')
  const [observaciones, setObservaciones] = useState('')
  const [foto, setFoto] = useState(null)
  const [posicion, setPosicion] = useState(null)
  const [error, setError] = useState('')
  const [guardando, setGuardando] = useState(false)

  useEffect(() => {
    proyectosEnEjecucion()
      .then((lista) => {
        setProyectos(lista)
        if (lista.length === 1) setProyectoId(lista[0].id)
      })
      .catch((err) => setError(mensajeDe(err)))
  }, [])

  // El GPS funciona sin internet; si el equipo no tiene, se escribe la ubicación a mano.
  const ubicar = () =>
    navigator.geolocation?.getCurrentPosition(
      (p) => setPosicion({ latitud: p.coords.latitude.toFixed(6), longitud: p.coords.longitude.toFixed(6), automatica: true }),
      () => setPosicion((actual) => actual ?? { latitud: '', longitud: '' }),
      { enableHighAccuracy: true, timeout: 15_000, maximumAge: 60_000 },
    ) ?? undefined
  useEffect(() => {
    if (navigator.geolocation) ubicar()
    else setPosicion({ latitud: '', longitud: '' })
  }, [])

  if (!proyectos) return <Cargando titulo="Avance del ganado" error={error} />
  if (proyectos.length === 0)
    return (
      <Tarjeta titulo="Avance del ganado">
        <Vacio>No tienes proyectos en ejecución. Aparecen acá cuando el ganado llega a tu predio.</Vacio>
        <Link to="/avance/pendientes">Ver avances guardados en este equipo</Link>
      </Tarjeta>
    )

  const proyecto = proyectos.find((p) => p.id === proyectoId)
  const esLecheria = proyecto?.linea === 'Lecheria'

  async function guardar(e) {
    e.preventDefault()
    setError('')
    if (!proyecto) return setError('Elige el proyecto.')
    if (cabezas === '') return setError('Indica las cabezas vivas.')
    if (!medida) return setError(esLecheria ? 'Indica los litros por día.' : 'Indica el peso promedio.')
    if (!foto) return setError('Toma o elige una foto de evidencia.')
    if (!posicion?.latitud || !posicion?.longitud) return setError('Falta la ubicación: permite el GPS o escríbela.')
    setGuardando(true)
    try {
      const { latitud, longitud } = posicion
      const datos = { fechaMedicion: new Date().toISOString(), cabezasVivas: cabezas, latitud, longitud, observaciones, [esLecheria ? 'litrosPorDia' : 'pesoPromedioKg']: medida }
      await registrarAvance(usuario.id, proyecto, datos, foto)
      navegar('/avance/pendientes')
    } catch (err) {
      setError(mensajeDe(err))
      setGuardando(false)
    }
  }

  return (
    <Tarjeta titulo="Avance del ganado" subtitulo="Funciona sin señal: se guarda en el celular y se envía al reconectar.">
      <form onSubmit={guardar} className="formulario">
        <Campo etiqueta="Proyecto">
          <select value={proyectoId} onChange={(e) => setProyectoId(e.target.value)}>
            <option value="">Elegir…</option>
            {proyectos.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre} · {textoLinea(p.linea)}
              </option>
            ))}
          </select>
        </Campo>
        <div className="fila">
          <Campo etiqueta="Cabezas vivas">
            <input type="number" inputMode="numeric" min="0" placeholder="40" value={cabezas} onChange={(e) => setCabezas(e.target.value)} />
          </Campo>
          <Campo etiqueta={esLecheria ? 'Litros por día' : 'Peso promedio (kg)'}>
            <input type="number" inputMode="decimal" min="0" step="any" placeholder={esLecheria ? '450' : '240'} value={medida} onChange={(e) => setMedida(e.target.value)} />
          </Campo>
        </div>
        <Campo etiqueta="Foto de evidencia">
          <Archivo texto="Tomar o elegir foto" accept="image/jpeg,image/png" alElegir={setFoto} />
        </Campo>
        <Campo etiqueta="Ubicación" ayuda={posicion?.automatica ? 'Tomada del GPS.' : 'Si el GPS no responde, escribe las coordenadas del predio.'}>
          <div className="fila">
            <input inputMode="decimal" aria-label="Latitud" placeholder="Latitud" value={posicion?.latitud ?? ''} onChange={(e) => setPosicion({ ...posicion, latitud: e.target.value, automatica: false })} />
            <input inputMode="decimal" aria-label="Longitud" placeholder="Longitud" value={posicion?.longitud ?? ''} onChange={(e) => setPosicion({ ...posicion, longitud: e.target.value, automatica: false })} />
          </div>
        </Campo>
        <Campo etiqueta="Observaciones">
          <textarea placeholder="Buen apetito, pastura suficiente" value={observaciones} onChange={(e) => setObservaciones(e.target.value)} />
        </Campo>
        <button className="boton" disabled={guardando}>
          {guardando ? 'Guardando…' : 'Guardar avance'}
        </button>
        <Aviso>{error}</Aviso>
        <Link to="/avance/pendientes">Avances de este equipo</Link>
      </form>
    </Tarjeta>
  )
}
