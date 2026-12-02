import { Link } from 'react-router'
import { api, formatoBs, formatoDia, formatoFecha, textoEstadoReclamo } from '../../api'
import { Aviso, AvisoFormulario, Campo, Cargando, Tarjeta, Vacio, useDatos, useFormulario } from '../../componentes'

/** CU «Gestionar reclamo al seguro» (RF-21): extiende «Gestionar incidencias» cuando la pérdida está asegurada. */
export default function Reclamos() {
  const { datos, error, recargar } = useDatos('/incidencias?soloConReclamo=true')
  if (!datos) return <Cargando titulo="Reclamos al seguro" error={error} />
  return (
    <Tarjeta titulo="Reclamos al seguro" subtitulo="Nacen de una incidencia validada. Si la aseguradora paga, el dinero entra al proyecto." ancha>
      {datos.length === 0 && <Vacio>No hay incidencias validadas para reclamar.</Vacio>}
      <ul className="lista">
        {datos.map((i) => (
          <li key={i.id} className="item">
            <div className="item-cabecera">
              <strong>
                {i.tipo} · {i.proyecto}
              </strong>
              <span className={`chip chip-${i.reclamo?.estado ?? 'Pendiente'}`}>{i.reclamo ? textoEstadoReclamo[i.reclamo.estado] : 'Sin reclamar'}</span>
            </div>
            <div className="tenue">
              {formatoDia(i.fechaOcurrencia)} · {i.cabezasAfectadas} cabezas · <Link to={`/incidencias/${i.id}`}>ver incidencia</Link>
            </div>
            {!i.reclamo && <Presentar id={i.id} alGuardar={recargar} />}
            {i.reclamo && (
              <div className="tenue">
                {i.reclamo.aseguradora} · póliza {i.reclamo.numeroPoliza} · reclamado {formatoBs(i.reclamo.montoReclamadoBs)} · {formatoFecha(i.reclamo.fechaPresentacion)}
              </div>
            )}
            {i.reclamo?.estado === 'Presentado' && <Responder id={i.id} alGuardar={recargar} />}
            {i.reclamo?.respuesta && (
              <Aviso tipo={i.reclamo.estado === 'Pagado' ? 'ok' : 'info'}>
                {i.reclamo.montoIndemnizadoBs ? `Pagó ${formatoBs(i.reclamo.montoIndemnizadoBs)}. ` : ''}
                {i.reclamo.respuesta}
              </Aviso>
            )}
          </li>
        ))}
      </ul>
    </Tarjeta>
  )
}

function Presentar({ id, alGuardar }) {
  const f = useFormulario({ aseguradora: '', numeroPoliza: '', montoReclamadoBs: '' })
  async function enviar(e) {
    e.preventDefault()
    const cuerpo = { ...f.valores, montoReclamadoBs: Number(f.valores.montoReclamadoBs) }
    if (await f.enviar(() => api(`/incidencias/${id}/reclamo`, { cuerpo }))) alGuardar()
  }
  return (
    <form onSubmit={enviar} className="formulario" noValidate>
      <div className="rejilla">
        <Campo etiqueta="Aseguradora" error={f.error('aseguradora')}>
          <input placeholder="Nombre de la aseguradora" {...f.campo('aseguradora')} />
        </Campo>
        <Campo etiqueta="Póliza" error={f.error('numeroPoliza')}>
          <input placeholder="POL-2026-118" {...f.campo('numeroPoliza')} />
        </Campo>
        <Campo etiqueta="Monto (Bs)" error={f.error('montoReclamadoBs')}>
          <input type="number" min="0" step="any" placeholder="4000" {...f.campo('montoReclamadoBs')} />
        </Campo>
      </div>
      <button className="boton boton-secundario" disabled={f.enviando}>
        Presentar reclamo
      </button>
      <AvisoFormulario f={f} />
    </form>
  )
}

function Responder({ id, alGuardar }) {
  const f = useFormulario({ montoIndemnizadoBs: '', respuesta: '' })
  async function enviar(pagado) {
    const cuerpo = { pagado, montoIndemnizadoBs: pagado ? Number(f.valores.montoIndemnizadoBs) : null, respuesta: f.valores.respuesta }
    if (await f.enviar(() => api(`/incidencias/${id}/reclamo/respuesta`, { cuerpo }))) alGuardar()
  }
  return (
    <div className="formulario">
      <div className="fila">
        <Campo etiqueta="Respuesta de la aseguradora" error={f.error('respuesta')}>
          <input placeholder="Cubierto según la póliza" {...f.campo('respuesta')} />
        </Campo>
        <Campo etiqueta="Pagó (Bs)" error={f.error('montoIndemnizadoBs')}>
          <input type="number" min="0" step="any" {...f.campo('montoIndemnizadoBs')} />
        </Campo>
      </div>
      <div className="acciones">
        <button className="boton" disabled={f.enviando} onClick={() => enviar(true)}>
          Registrar pago
        </button>
        <button className="boton boton-peligro" disabled={f.enviando} onClick={() => enviar(false)}>
          Lo rechazó
        </button>
      </div>
      <AvisoFormulario f={f} />
    </div>
  )
}
