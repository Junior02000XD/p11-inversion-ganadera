import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { api, formatoBs, formatoFecha, mensajeDe, textoEstadoInversion } from '../../api'
import { Aviso, Progreso, Tarjeta } from '../../componentes'
import { consulta, FiltrosCatalogo, sinFiltros } from './Catalogo'

// GET /catalogo?…   → proyectos con la ronda abierta, con los mismos filtros que el Catálogo
// GET /inversiones  → mis inversiones: [{ id, proyecto, montoBs, estado, fechaLimiteReserva, codigoConstancia, ... }]

/** Adónde sigue una inversión según su estado: firmar, pagar o ver la constancia. */
const siguientePaso = (i) =>
  ({
    Reservada: { texto: 'Firmar contrato', ruta: `/inversiones/${i.id}/contrato` },
    Firmada: { texto: 'Pagar con QR', ruta: `/inversiones/${i.id}/pago` },
    Pagada: { texto: 'Ver constancia', ruta: `/portafolio/${i.id}` },
  })[i.estado]

/** Lleva la vista a una tarjeta de esta misma pantalla. */
const irA = (id) => document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' })

/** CU «Invertir en un proyecto» (RF-13 a RF-16): proyectos con la ronda abierta y mis inversiones. */
export default function Inversiones() {
  const [filtros, setFiltros] = useState(sinFiltros)
  const [proyectos, setProyectos] = useState(null)
  const [mias, setMias] = useState([])
  const [error, setError] = useState('')

  // Mis inversiones se piden una vez; los proyectos, cada vez que cambia un filtro (filtra la API).
  useEffect(() => {
    api('/inversiones')
      .then(setMias)
      .catch((err) => setError(mensajeDe(err)))
  }, [])

  useEffect(() => {
    api(`/catalogo${consulta(filtros)}`)
      .then(setProyectos)
      .catch((err) => setError(mensajeDe(err)))
  }, [filtros])

  const conFiltros = Object.values(filtros).some((valor) => valor !== '')

  // Reservas sin terminar: la API ya marcó como vencidas las que pasaron su plazo.
  const porTerminar = mias.filter((i) => i.estado === 'Reservada' || i.estado === 'Firmada').length

  return (
    <div className="pila">
      <Tarjeta id="proyectos-abiertos" titulo="Invertir en un proyecto" subtitulo="Elige el monto, firma el contrato con un código y paga con QR." ancha>
        {mias.length > 0 && (
          <button type="button" className="boton-texto salto" onClick={() => irA('mis-inversiones')}>
            Ir a mis inversiones ({mias.length}){porTerminar > 0 && ` · ${porTerminar} por terminar`} ↓
          </button>
        )}
        <FiltrosCatalogo filtros={filtros} alCambiar={setFiltros} />
        {conFiltros && (
          <button type="button" className="boton-texto" onClick={() => setFiltros(sinFiltros)}>
            Quitar filtros
          </button>
        )}
        <Aviso>{error}</Aviso>
        {proyectos === null && !error && <p className="cargando">Cargando…</p>}
        {proyectos?.length === 0 && (
          <p className="tenue">{conFiltros ? 'Sin proyectos que coincidan con el filtro.' : 'No hay proyectos con la ronda abierta.'}</p>
        )}
        <ul className="lista">
          {proyectos?.map((p) => (
            <li key={p.id} className="item">
              <div className="item-cabecera">
                <strong>{p.nombre}</strong>
                <span className="tenue">recibe inversiones hasta {formatoFecha(p.fechaCierrePrevista)}</span>
              </div>
              <Progreso porcentaje={p.porcentajeFinanciado} marca={(p.financiamientoMinimoBs / p.metaBs) * 100} />
              <div className="tenue">
                Reunido {formatoBs(p.recaudadoBs)} de {formatoBs(p.metaBs)} · Falta reunir {formatoBs(p.cupoDisponibleBs)} · inversión mínima {formatoBs(p.inversionMinimaBs)}
              </div>
              <Link className="boton" to={`/inversiones/nueva/${p.id}`}>
                Invertir
              </Link>
            </li>
          ))}
        </ul>
      </Tarjeta>

      {mias.length > 0 && (
        <Tarjeta id="mis-inversiones" titulo="Mis inversiones" ancha>
          <button type="button" className="boton-texto salto" onClick={() => irA('proyectos-abiertos')}>
            ↑ Volver a los proyectos
          </button>
          <div className="tabla-scroll">
            <table className="tabla">
              <thead>
                <tr>
                  <th>Proyecto</th>
                  <th>Monto</th>
                  <th>Estado</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {mias.map((i) => (
                  <tr key={i.id}>
                    <td>
                      {i.proyecto}
                      <div className="tenue">{formatoFecha(i.fechaCreacion)}</div>
                    </td>
                    <td>{formatoBs(i.montoBs)}</td>
                    <td>
                      <span className={`chip chip-${i.estado}`}>{textoEstadoInversion[i.estado]}</span>
                    </td>
                    <td>{siguientePaso(i) && <Link to={siguientePaso(i).ruta}>{siguientePaso(i).texto}</Link>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Tarjeta>
      )}
    </div>
  )
}
