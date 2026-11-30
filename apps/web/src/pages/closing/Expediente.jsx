import { useState } from 'react'
import { useParams } from 'react-router'
import { formatoBs, formatoFecha, textoEstadoProyecto, textoLinea, textoMovimiento } from '../../api'
import { Cargando, Cifras, Recorrido, Tarjeta, Vacio, VerDocumento, useDatos } from '../../componentes'

const PESTANAS = ['Línea de tiempo', 'Dinero']
const PASOS = ['Financiamiento', 'Compra y traslado', 'Ejecución', 'Venta', 'Liquidación', 'Liquidado']
const paso = { EnFinanciamiento: 0, CerradoSinFondos: 0, EnCompraYTraslado: 1, EnEjecucion: 2, Vendido: 3, EnLiquidacion: 4, Liquidado: 5 }
const textoEvento = { Publicacion: 'Publicación', Liquidacion: 'Liquidación', ReclamoSeguro: 'Seguro' }

/** RF-22 y RNF-09: la línea de tiempo del proyecto con sus documentos, y el dinero que entró y salió (mockup 11b). */
export default function Expediente() {
  const { id } = useParams()
  const { datos, error } = useDatos(`/expedientes/${id}`)
  const [pestana, setPestana] = useState(PESTANAS[0])
  const [tipo, setTipo] = useState('')
  if (!datos) return <Cargando titulo="Expediente digital" error={error} />

  const { ficha, cronologia, documentos } = datos
  const tipos = [...new Set(cronologia.map((e) => e.tipo))]
  const eventos = cronologia.filter((e) => !tipo || e.tipo === tipo)

  return (
    <Tarjeta titulo={ficha.nombre} subtitulo={`Expediente digital · ${textoLinea(ficha.linea)} · ${textoEstadoProyecto[ficha.estado]}`} ancha>
      <Recorrido pasos={PASOS} actual={paso[ficha.estado] ?? 0} />
      <div className="segmentado" role="tablist">
        {PESTANAS.map((p) => (
          <button key={p} type="button" role="tab" aria-selected={pestana === p} className={pestana === p ? 'activo' : ''} onClick={() => setPestana(p)}>
            {p}
          </button>
        ))}
      </div>
      {pestana === 'Dinero' ? (
        <Dinero id={id} />
      ) : (
        <>
          <div className="filtro-tipos">
            <button className={`chip ${tipo === '' ? 'chip-activo' : ''}`} onClick={() => setTipo('')}>
              Todo ({cronologia.length})
            </button>
            {tipos.map((t) => (
              <button key={t} className={`chip ${tipo === t ? 'chip-activo' : ''}`} onClick={() => setTipo(t)}>
                {textoEvento[t] ?? t}
              </button>
            ))}
          </div>
          <ol className="linea-tiempo">
            {eventos.map((e, i) => (
              <li key={i} className={`evento evento-${e.tipo}`}>
                <div className="tenue">
                  {formatoFecha(e.fecha)} · {textoEvento[e.tipo] ?? e.tipo}
                </div>
                <div>{e.descripcion}</div>
                <VerDocumento id={e.documentoId} />
              </li>
            ))}
          </ol>
          <p className="nota">{documentos.length} documentos guardados y cifrados en este expediente.</p>
        </>
      )}
    </Tarjeta>
  )
}

function Dinero({ id }) {
  const { datos, error } = useDatos(`/expedientes/${id}/conciliacion`)
  if (!datos) return <p className="tenue">{error || 'Cargando…'}</p>
  if (datos.movimientos.length === 0) return <Vacio>Todavía no entró dinero a este proyecto.</Vacio>
  return (
    <>
      <Cifras items={[['Entró', formatoBs(datos.entradasBs)], ['Salió', formatoBs(datos.salidasBs)], ['Saldo', formatoBs(datos.saldoBs), datos.saldoBs === 0 ? 'ok' : undefined]]} />
      <div className="tabla-scroll">
        <table className="tabla">
          <thead>
            <tr>
              <th>Fecha</th>
              <th>Movimiento</th>
              <th className="numero">Monto</th>
            </tr>
          </thead>
          <tbody>
            {datos.movimientos.map((m, i) => (
              <tr key={i}>
                <td>{formatoFecha(m.fecha)}</td>
                <td>
                  {textoMovimiento[m.tipo]}
                  <div className="tenue">
                    {m.descripcion}
                    {m.referencia ? ` · ${m.referencia}` : ''}
                  </div>
                </td>
                <td className={`numero ${m.montoConSigno < 0 ? 'negativo' : 'positivo'}`}>{(m.montoConSigno < 0 ? '−' : '+') + formatoBs(m.montoBs)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="nota">Cada boliviano queda ligado a este proyecto. Cuando se liquida, el saldo tiene que ser cero.</p>
    </>
  )
}
