import { useState } from 'react'
import { useNavigate } from 'react-router'
import { Archivo, Aviso, Campo, Tarjeta } from '../../componentes'
import { fotoReducida } from '../../fotoLocal'

/** RF-20: el productor reporta mortalidad, enfermedad, robo o clima, con evidencia (mockup 10a). */
export default function NuevaIncidencia() {
  const navegar = useNavigate()
  const [foto, setFoto] = useState(null)
  const [error, setError] = useState('')
  const [ubicacion, setUbicacion] = useState(null)
  const [estadoUbicacion, setEstadoUbicacion] = useState('')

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

  async function enviar(e) {
    e.preventDefault()
    if (!foto) return setError('Adjunta al menos una evidencia.')
    const formulario = e.currentTarget
    const registro = { id: crypto.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(16).slice(2)}`, tipo: formulario.tipo.value, fecha: new Date().toISOString(), estado: 'Pendiente', detalle: formulario.descripcion.value, cabezas: Number(formulario.cabezas.value || 0), fotoNombre: foto.name, fotoData: await fotoReducida(foto), ubicacion }
    try {
      const existentes = JSON.parse(localStorage.getItem('p11.incidencias') ?? '[]')
      localStorage.setItem('p11.incidencias', JSON.stringify([registro, ...existentes]))
    } catch {
      setError('No se pudo guardar en el teléfono. Libera espacio del navegador e inténtalo de nuevo.')
      return
    }
    navegar('/incidencias')
  }

  return (
    <Tarjeta titulo="Nueva incidencia" subtitulo="Engorde Chiquitania 2026">
      <form onSubmit={enviar} className="formulario">
        <Campo etiqueta="Tipo">
          <select name="tipo">
            <option>Mortalidad</option>
            <option>Enfermedad</option>
            <option>Robo</option>
            <option>Clima</option>
          </select>
        </Campo>
        <Campo etiqueta="Cabezas afectadas">
          <input name="cabezas" type="number" min="0" placeholder="2" />
        </Campo>
        <Campo etiqueta="Descripción">
          <textarea name="descripcion" placeholder="Dos animales con fiebre" />
        </Campo>
        <Campo etiqueta="Foto de evidencia">
          <Archivo texto="Tomar o elegir foto" accept="image/*" capture="environment" alElegir={setFoto} />
        </Campo>
        <div className="menu">
          <button className="boton boton-secundario" type="button" onClick={capturarUbicacion}>Capturar ubicación GPS</button>
          {estadoUbicacion && <Aviso tipo={ubicacion ? 'ok' : 'info'}>{estadoUbicacion}</Aviso>}
          {ubicacion && <small>GPS: {ubicacion.latitud.toFixed(5)}, {ubicacion.longitud.toFixed(5)}</small>}
        </div>
        <button className="boton">Enviar reporte</button>
        <Aviso>{error}</Aviso>
      </form>
    </Tarjeta>
  )
}
