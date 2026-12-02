import { useState } from 'react'
import { useNavigate } from 'react-router'
import { Archivo, Aviso, Campo, Tarjeta } from '../../componentes'
import { fotoReducida } from '../../fotoLocal'

/** RF-18: el productor registra el avance del lote; sin señal se guarda en el teléfono (RNF-04, mockup 08a). */
export default function Avance() {
  const navegar = useNavigate()
  const [sinConexion, setSinConexion] = useState(!navigator.onLine)
  const [cabezas, setCabezas] = useState('')
  const [peso, setPeso] = useState('')
  const [foto, setFoto] = useState(null)
  const [ubicacion, setUbicacion] = useState(null)
  const [estadoUbicacion, setEstadoUbicacion] = useState('')
  const [error, setError] = useState('')

  function capturarUbicacion() {
    if (!navigator.geolocation) return setEstadoUbicacion('Este navegador no permite obtener GPS.')
    setEstadoUbicacion('Solicitando ubicación…')
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => {
        setUbicacion({ latitud: coords.latitude, longitud: coords.longitude, precisionMetros: Math.round(coords.accuracy) })
        setEstadoUbicacion(`Ubicación capturada (precisión aproximada: ${Math.round(coords.accuracy)} m).`)
      },
      () => setEstadoUbicacion('No se obtuvo ubicación. Revisa el permiso de GPS del navegador.'),
      { enableHighAccuracy: true, timeout: 12000, maximumAge: 0 },
    )
  }

  async function guardar(e) {
    e.preventDefault()
    if (!cabezas) return setError('Campo obligatorio: cabezas vivas.')
    if (!peso) return setError('Campo obligatorio: peso promedio.')
    const avance = {
      id: crypto.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(16).slice(2)}`, fecha: new Date().toISOString(), estado: 'Pendiente',
      cabezas: Number(cabezas), pesoKg: Number(peso), observaciones: e.currentTarget.observaciones.value,
      fotoNombre: foto?.name ?? null, fotoData: await fotoReducida(foto), ubicacion,
    }
    try {
      const pendientes = JSON.parse(localStorage.getItem('p11.avances') ?? '[]')
      localStorage.setItem('p11.avances', JSON.stringify([avance, ...pendientes]))
    } catch {
      setError('No se pudo guardar en el teléfono. Libera espacio del navegador e inténtalo de nuevo.')
      return
    }
    navegar('/avance/pendientes', { state: { nuevo: sinConexion } })
  }

  return (
    <Tarjeta titulo="Avance del lote" subtitulo="Engorde Chiquitania 2026">
      <form onSubmit={guardar} className="formulario">
        <label className="casilla">
          <input type="checkbox" checked={sinConexion} onChange={(e) => setSinConexion(e.target.checked)} />
          Sin conexión (se guarda en el teléfono)
        </label>
        <Campo etiqueta="Cabezas vivas">
          <input type="number" min="0" placeholder="118" value={cabezas} onChange={(e) => setCabezas(e.target.value)} />
        </Campo>
        <Campo etiqueta="Peso promedio (kg)">
          <input type="number" min="0" placeholder="340" value={peso} onChange={(e) => setPeso(e.target.value)} />
        </Campo>
        <Campo etiqueta="Observaciones">
          <textarea name="observaciones" placeholder="Buen apetito" />
        </Campo>
        <Campo etiqueta="Foto de evidencia">
          <Archivo texto="Tomar o elegir foto" accept="image/*" capture="environment" alElegir={setFoto} />
        </Campo>
        <div className="menu">
          <button className="boton boton-secundario" type="button" onClick={capturarUbicacion}>Capturar ubicación GPS</button>
          {estadoUbicacion && <Aviso tipo={ubicacion ? 'ok' : 'info'}>{estadoUbicacion}</Aviso>}
          {ubicacion && <small>GPS: {ubicacion.latitud.toFixed(5)}, {ubicacion.longitud.toFixed(5)}</small>}
        </div>
        <button className="boton">Guardar avance</button>
        <Aviso>{error}</Aviso>
      </form>
    </Tarjeta>
  )
}
