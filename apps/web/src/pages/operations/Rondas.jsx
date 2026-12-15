import { Link } from 'react-router'
import { formatoBs, formatoFecha, textoEstadoRonda } from '../../api'
import { Cargando, Progreso, Tarjeta, Vacio, useDatos } from '../../componentes'

// GET /rondas → [{ proyectoId, proyecto, estado, metaBs, financiamientoMinimoBs, recaudadoBs, inversionistas, fechaCierrePrevista, fechaCierreReal, ... }]

/** CU «Cerrar ronda de financiamiento» (RF-17): la ronda se cierra sola y acá se ve cómo va o cómo cerró. */
export default function Rondas() {
  const { datos, error } = useDatos('/rondas')
  if (!datos) return <Cargando titulo="Rondas de financiamiento" error={error} />

  return (
    <Tarjeta titulo="Rondas de financiamiento" subtitulo="Se cierran solas en su fecha, o antes si se pagó toda la meta. Si no llegan al mínimo, se devuelven los aportes." ancha>
      {datos.length === 0 && <Vacio>No participas en ninguna ronda todavía.</Vacio>}
      <ul className="lista">
        {datos.map((r) => (
          <li key={r.proyectoId} className="item">
            <div className="item-cabecera">
              <strong>{r.proyecto}</strong>
              <span className={`chip chip-${r.estado}`}>{textoEstadoRonda[r.estado]}</span>
            </div>
            <Progreso porcentaje={(r.recaudadoBs / r.metaBs) * 100} marca={(r.financiamientoMinimoBs / r.metaBs) * 100} />
            <div className="tenue">
              Reunido {formatoBs(r.recaudadoBs)} de {formatoBs(r.metaBs)} · mínimo para arrancar {formatoBs(r.financiamientoMinimoBs)} ·{' '}
              {r.fechaCierreReal ? `cerró el ${formatoFecha(r.fechaCierreReal)}` : `cierra el ${formatoFecha(r.fechaCierrePrevista)}`}
            </div>
            <Link className="boton boton-secundario" to={`/rondas/${r.proyectoId}`}>
              Ver ronda
            </Link>
          </li>
        ))}
      </ul>
    </Tarjeta>
  )
}
