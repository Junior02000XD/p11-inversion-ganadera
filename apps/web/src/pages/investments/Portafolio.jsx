import { Link } from 'react-router'
import { formatoBs, formatoNumero, formatoPct, textoEstadoInversion, textoEstadoProyecto } from '../../api'
import { Cargando, Cifras, Tarjeta, Vacio, useDatos } from '../../componentes'

// GET /portafolio → { invertidoActivoBs, cobradoBs, resultadoBs, participaciones: [{ inversion, estadoProyecto, cobradoBs, resultadoBs, constanciaCobro }] }

const conSigno = (n) => (n >= 0 ? '+' : '−') + formatoBs(Math.abs(n))

/** RF-16 y RF-26: participaciones activas y cerradas, con su estado, monto y resultado (mockup 11a). */
export default function Portafolio() {
  const { datos, error } = useDatos('/portafolio')
  if (!datos) return <Cargando titulo="Mi portafolio" error={error} />

  return (
    <Tarjeta titulo="Mi portafolio" subtitulo="Lo que tienes invertido y lo que ya cobraste." ancha>
      {datos.participaciones.length === 0 ? (
        <Vacio>
          Todavía no invertiste. Explora el <Link to="/catalogo">catálogo</Link> y simula tu primer proyecto.
        </Vacio>
      ) : (
        <>
          <Cifras
            items={[
              ['Invertido hoy', formatoBs(datos.invertidoActivoBs)],
              ['Ya cobraste', formatoBs(datos.cobradoBs)],
              ['Resultado de lo cerrado', conSigno(datos.resultadoBs), datos.resultadoBs < 0 ? 'peligro' : 'ok'],
            ]}
          />
          <ul className="lista">
            {datos.participaciones.map(({ inversion: i, estadoProyecto, cobradoBs, resultadoBs, constanciaCobro }) => (
              <li key={i.id} className="item">
                <div className="item-cabecera">
                  <strong>{i.proyecto}</strong>
                  <span className={`chip chip-${i.estado}`}>{i.estado === 'Pagada' ? textoEstadoProyecto[estadoProyecto] : textoEstadoInversion[i.estado]}</span>
                </div>
                <div className="tenue">
                  Aporte {formatoBs(i.montoBs)}
                  {i.estado !== 'Devuelta' && (
                    <>
                      {' '}· {formatoPct(i.participacionPct)}
                      {i.participacionDefinitiva ? '' : ' (provisional)'}
                      {i.participacionKg ? ` · ≈ ${formatoNumero(i.participacionKg)} kg` : ''}
                    </>
                  )}
                </div>
                {cobradoBs != null && (
                  <div>
                    Cobraste <strong>{formatoBs(cobradoBs)}</strong>{' '}
                    <span className={resultadoBs < 0 ? 'negativo' : 'positivo'}>({conSigno(resultadoBs)})</span>
                    {constanciaCobro && <span className="tenue"> · constancia {constanciaCobro}</span>}
                  </div>
                )}
                <div className="enlaces">
                  <Link to={`/portafolio/${i.id}`}>Constancia {i.codigoConstancia}</Link>
                  <Link to={`/expedientes/${i.proyectoId}`}>Ver expediente</Link>
                </div>
              </li>
            ))}
          </ul>
          <p className="nota">El resultado de un proyecto en curso se conoce al liquidarlo. La rentabilidad no está garantizada.</p>
        </>
      )}
    </Tarjeta>
  )
}
