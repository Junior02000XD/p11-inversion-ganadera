import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { api, formatoBs, formatoFecha, formatoPct, mensajeDe, textoEstadoProyecto } from '../../api'
import { Aviso, Cargando, Datos, Progreso, Tarjeta, useDatos } from '../../componentes'
import { ADMINISTRADOR } from '../../roles'
import { useSesion } from '../../sesion'

/** RF-17: cómo va o cómo cerró una ronda: financiada (mockup 07a) o sin llegar al mínimo (mockup 07b). */
export default function Ronda() {
  const { id } = useParams()
  const { usuario } = useSesion()
  const { datos: r, error, recargar } = useDatos(`/rondas/${id}`)
  const [errorCierre, setErrorCierre] = useState('')
  if (!r) return <Cargando titulo="Ronda" error={error} />

  async function adelantar() {
    try {
      await api(`/rondas/${id}/cerrar`, { metodo: 'POST' })
      setErrorCierre('')
      await recargar()
    } catch (err) {
      setErrorCierre(mensajeDe(err))
    }
  }

  const titulo = { Abierta: 'Ronda abierta', Financiada: 'Ronda financiada', SinFondos: 'Ronda cerrada sin fondos' }[r.estado]
  return (
    <Tarjeta titulo={titulo} subtitulo={r.proyecto}>
      <Progreso porcentaje={(r.recaudadoBs / r.metaBs) * 100} marca={(r.financiamientoMinimoBs / r.metaBs) * 100} />
      <Datos
        filas={[
          ['Recaudado', `${formatoBs(r.recaudadoBs)} de ${formatoBs(r.metaBs)}`],
          ['Mínimo para arrancar', formatoBs(r.financiamientoMinimoBs)],
          ['Inversionistas', r.inversionistas],
          ['Abrió', formatoFecha(r.fechaApertura)],
          [r.fechaCierreReal ? 'Cerró' : 'Cierra', formatoFecha(r.fechaCierreReal ?? r.fechaCierrePrevista)],
          ['El proyecto está', textoEstadoProyecto[r.estadoProyecto]],
          ...(r.miAporteBs != null ? [['Tu aporte', formatoBs(r.miAporteBs)]] : []),
          ...(r.miAporteBs != null && r.estado !== 'SinFondos'
            ? [[r.estado === 'Financiada' ? 'Tu participación definitiva' : 'Tu participación provisional', formatoPct(r.miParticipacionPct)]]
            : []),
        ]}
      />
      {r.estado === 'Financiada' && <Aviso tipo="ok">Se alcanzó el financiamiento. La participación se calcula sobre lo recaudado, así que todas suman 100 %.</Aviso>}
      {r.estado === 'SinFondos' && (
        <Aviso tipo="info">No alcanzó el mínimo. {r.miAporteBs != null ? `Te devolvimos ${formatoBs(r.miAporteBs)}.` : 'Se devolvieron todos los aportes.'}</Aviso>
      )}
      <div className="menu">
        <Link className="boton" to={`/expedientes/${id}`}>
          Ver expediente
        </Link>
        {r.estado === 'Abierta' && usuario.rol === ADMINISTRADOR && (
          <button className="boton boton-secundario" onClick={adelantar}>
            Adelantar el cierre
          </button>
        )}
        <Aviso>{errorCierre}</Aviso>
      </div>
    </Tarjeta>
  )
}
