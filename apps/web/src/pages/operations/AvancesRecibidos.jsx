import { useState } from 'react'
import { api, formatoFecha, formatoNumero, mensajeDe, textoEstadoAvance } from '../../api'
import { Aviso, Cargando, Tarjeta, Vacio, VerDocumento, useDatos } from '../../componentes'

/** CU «Registrar avance productivo», parte del analista: valida o descarta lo que quedó fuera de rango (RF-19). */
export default function AvancesRecibidos() {
  const { datos: avances, error, recargar } = useDatos('/avances')
  const { datos: proyectos } = useDatos('/expedientes')
  if (!avances || !proyectos) return <Cargando titulo="Avances recibidos" error={error} />
  const nombre = (id) => proyectos.find((p) => p.id === id)?.nombre ?? ''
  const observados = avances.filter((a) => a.estado === 'Observado')
  const resto = avances.filter((a) => a.estado !== 'Observado')

  return (
    <div className="pila">
      <Tarjeta titulo="Avances por revisar" subtitulo="El sistema los marcó porque se salen de lo esperable." ancha>
        {observados.length === 0 && <Vacio>No hay avances observados.</Vacio>}
        <ul className="lista">
          {observados.map((a) => (
            <AvanceObservado key={a.id} a={a} proyecto={nombre(a.proyectoId)} alDecidir={recargar} />
          ))}
        </ul>
      </Tarjeta>
      <Tarjeta titulo="Historial de avances" ancha>
        {resto.length === 0 && <Vacio>Todavía no hay avances.</Vacio>}
        <ul className="lista">
          {resto.map((a) => (
            <li key={a.id} className="item">
              <div className="item-cabecera">
                <strong>{nombre(a.proyectoId)}</strong>
                <span className={`chip chip-${a.estado}`}>{textoEstadoAvance[a.estado]}</span>
              </div>
              <Detalle a={a} />
              {a.comentarioRevision && <div className="tenue">Revisión: {a.comentarioRevision}</div>}
            </li>
          ))}
        </ul>
      </Tarjeta>
    </div>
  )
}

function Detalle({ a }) {
  return (
    <div className="tenue">
      {formatoFecha(a.fechaMedicion)} · {a.cabezasVivas} cabezas · {a.pesoPromedioKg ? `${formatoNumero(a.pesoPromedioKg)} kg promedio` : `${formatoNumero(a.litrosPorDia)} litros por día`} ·{' '}
      <a href={`https://www.openstreetmap.org/?mlat=${a.latitud}&mlon=${a.longitud}#map=14/${a.latitud}/${a.longitud}`} target="_blank" rel="noreferrer">
        ubicación
      </a>{' '}
      · <VerDocumento id={a.fotoId} texto="foto" />
    </div>
  )
}

function AvanceObservado({ a, proyecto, alDecidir }) {
  const [texto, setTexto] = useState('')
  const [error, setError] = useState('')

  async function decidir(aceptar) {
    if (!texto.trim()) return setError('Escribe qué verificaste con el productor.')
    try {
      await api(`/avances/${a.id}/revision`, { cuerpo: { aceptar, texto } })
      alDecidir()
    } catch (err) {
      setError(mensajeDe(err))
    }
  }

  return (
    <li className="item">
      <strong>{proyecto}</strong>
      <Detalle a={a} />
      <Aviso tipo="info">{a.motivoObservacion}</Aviso>
      <textarea className="motivo" placeholder="Qué verificaste con el productor" value={texto} onChange={(e) => setTexto(e.target.value)} />
      <div className="acciones">
        <button className="boton" onClick={() => decidir(true)}>
          Validar
        </button>
        <button className="boton boton-peligro" onClick={() => decidir(false)}>
          Descartar
        </button>
      </div>
      <Aviso>{error}</Aviso>
    </li>
  )
}
