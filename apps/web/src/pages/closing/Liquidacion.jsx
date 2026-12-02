import { useState } from 'react'
import { Link } from 'react-router'
import { api, formatoBs, formatoFecha, mensajeDe, textoEstadoLiquidacion, textoEstadoPago } from '../../api'
import { Aviso, AvisoFormulario, Campo, Cargando, Recorrido, Tarjeta, Vacio, useDatos, useFormulario } from '../../componentes'
import CalculoLiquidacion from './CalculoLiquidacion'

const PASOS = ['Cuentas', 'Calculada', 'Aprobada', 'Firme', 'Pagada']
const paso = { Calculada: 1, Aprobada: 2, EnReclamo: 2, Firme: 3, Pagada: 4 }

/** RF-23 y RF-24, parte del analista: calcula, aprueba con un código y responde reclamos (mockup 12b). */
export default function Liquidacion() {
  const { datos, error, recargar } = useDatos('/liquidaciones')
  if (!datos) return <Cargando titulo="Liquidaciones" error={error} />
  if (datos.length === 0)
    return (
      <Tarjeta titulo="Liquidaciones">
        <Vacio>No hay proyectos por liquidar. Aparecen cuando el productor entrega las cuentas.</Vacio>
      </Tarjeta>
    )
  return (
    <div className="pila">
      {datos.map((d) => (
        <ProyectoPorLiquidar key={d.proyecto.id} d={d} recargar={recargar} />
      ))}
    </div>
  )
}

function ProyectoPorLiquidar({ d, recargar }) {
  const l = d.vigente
  const [error, setError] = useState('')
  const accion = async (ruta, cuerpo) => {
    try {
      await api(`/liquidaciones/${d.proyecto.id}/${ruta}`, { metodo: 'POST', cuerpo })
      setError('')
      await recargar()
    } catch (err) {
      setError(mensajeDe(err))
    }
  }
  function devolver() {
    const texto = window.prompt('¿Qué tiene que corregir el productor?')
    if (texto?.trim()) accion('devolver', { texto })
  }

  return (
    <Tarjeta titulo={d.proyecto.nombre} subtitulo={l ? `Liquidación versión ${l.version} · ${textoEstadoLiquidacion[l.estado]}` : 'Cuentas entregadas, sin calcular'} ancha>
      <Recorrido pasos={PASOS} actual={l ? paso[l.estado] : 0} />
      <CalculoLiquidacion c={d.calculo} capitalBs={l?.capitalAportadoBs} />
      <div className="enlaces">
        <Link to={`/expedientes/${d.proyecto.id}`}>Ver facturas y movimientos en el expediente</Link>
      </div>
      <div className="menu">
        {!l && (
          <button className="boton" onClick={() => accion('calcular')}>
            Calcular liquidación
          </button>
        )}
        {l?.estado === 'Calculada' && <Aprobar id={d.proyecto.id} alAprobar={recargar} />}
        {(!l || ['Calculada', 'Aprobada', 'EnReclamo'].includes(l.estado)) && (
          <button className="boton boton-secundario" onClick={devolver}>
            Devolver las cuentas al productor
          </button>
        )}
        <Aviso>{error}</Aviso>
      </div>
      {l?.fechaLimiteReclamo && l.estado !== 'Pagada' && l.estado !== 'Firme' && <p className="nota">Se puede reclamar hasta el {formatoFecha(l.fechaLimiteReclamo)}.</p>}
      {l && l.estado !== 'Calculada' && <Pagos pagos={l.pagos} alResponder={recargar} />}
    </Tarjeta>
  )
}

function Aprobar({ id, alAprobar }) {
  const f = useFormulario({ codigo: '' })
  const [enviado, setEnviado] = useState(false)
  async function pedir() {
    if (await f.enviar(() => api(`/liquidaciones/${id}/aprobar/codigo`, { metodo: 'POST' }), 'Te enviamos un código a tu correo.')) setEnviado(true)
  }
  return (
    <div className="formulario panel">
      {!enviado ? (
        <button className="boton" onClick={pedir} disabled={f.enviando}>
          Aprobar: enviarme el código
        </button>
      ) : (
        <>
          <Campo etiqueta="Código para aprobar" error={f.error('codigo')}>
            <input className="otp" inputMode="numeric" maxLength={6} placeholder="______" {...f.campo('codigo')} />
          </Campo>
          <button
            className="boton"
            disabled={f.enviando || f.valores.codigo.length < 6}
            onClick={async () => (await f.enviar(() => api(`/liquidaciones/${id}/aprobar`, { cuerpo: f.valores }))) && alAprobar()}
          >
            Aprobar liquidación
          </button>
        </>
      )}
      <AvisoFormulario f={f} />
    </div>
  )
}

function Pagos({ pagos, alResponder }) {
  return (
    <>
      <h2>Pagos</h2>
      <ul className="lista">
        {pagos.map((p) => {
          const abierto = p.reclamos.find((r) => r.estado === 'Abierto')
          return (
            <li key={p.id} className="item">
              <div className="item-cabecera">
                <strong>{p.inversionista}</strong>
                <span className={`chip chip-${p.estado}`}>{textoEstadoPago[p.estado]}</span>
              </div>
              <div className="tenue">
                Capital {formatoBs(p.capitalBs)} + utilidad {formatoBs(p.utilidadBs)} = <strong>{formatoBs(p.montoBs)}</strong>
                {p.codigoConstancia && ` · constancia ${p.codigoConstancia}`}
              </div>
              {p.motivoFallo && <Aviso>La transferencia falló: {p.motivoFallo}</Aviso>}
              {abierto && <Responder pago={p} reclamo={abierto} alResponder={alResponder} />}
            </li>
          )
        })}
      </ul>
    </>
  )
}

function Responder({ pago, reclamo, alResponder }) {
  const f = useFormulario({ texto: '' })
  const responder = async (aceptar) =>
    (await f.enviar(() => api(`/liquidaciones/pagos/${pago.id}/reclamo/respuesta`, { cuerpo: { aceptar, texto: f.valores.texto } }))) && alResponder()
  return (
    <div className="formulario">
      <Aviso tipo="info">Reclamo: {reclamo.motivo}</Aviso>
      <Campo etiqueta="Respuesta" error={f.error('texto')}>
        <textarea placeholder="Qué revisaste y con qué documento" {...f.campo('texto')} />
      </Campo>
      <div className="acciones">
        <button className="boton" disabled={f.enviando} onClick={() => responder(true)}>
          Procede: recalcular
        </button>
        <button className="boton boton-secundario" disabled={f.enviando} onClick={() => responder(false)}>
          No procede
        </button>
      </div>
      <AvisoFormulario f={f} />
    </div>
  )
}
