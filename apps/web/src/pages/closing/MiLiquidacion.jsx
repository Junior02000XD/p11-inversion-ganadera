import { useState } from 'react'
import { Link } from 'react-router'
import { api, formatoBs, formatoFecha, textoEstadoLiquidacion, textoEstadoPago } from '../../api'
import { Aviso, AvisoFormulario, Campo, Cargando, Datos, Tarjeta, Vacio, useDatos, useFormulario } from '../../componentes'
import CalculoLiquidacion from './CalculoLiquidacion'

/** RF-24 y RF-25, parte del inversionista: ve la cuenta completa, da conformidad con un código o reclama (mockup 12c). */
export default function MiLiquidacion() {
  const { datos, error, recargar } = useDatos('/liquidaciones/mias')
  if (!datos) return <Cargando titulo="Mis liquidaciones" error={error} />
  if (datos.length === 0)
    return (
      <Tarjeta titulo="Mis liquidaciones">
        <Vacio>
          Todavía no tienes liquidaciones. Llegan cuando un proyecto de tu <Link to="/portafolio">portafolio</Link> vende y el analista aprueba la cuenta.
        </Vacio>
      </Tarjeta>
    )
  return <div className="pila">{datos.flatMap((l) => l.pagos.map((p) => <MiPago key={p.id} l={l} p={p} recargar={recargar} />))}</div>
}

function MiPago({ l, p, recargar }) {
  const vigente = l.estado !== 'Reemplazada'
  const puedeCobrar = vigente && ['Aprobada', 'Firme'].includes(l.estado) && ['Pendiente', 'Fallido'].includes(p.estado)
  const puedeReclamar = vigente && ['Aprobada', 'EnReclamo'].includes(l.estado) && p.estado === 'Pendiente'
  return (
    <Tarjeta titulo={l.proyecto} subtitulo={`Versión ${l.version} · ${textoEstadoLiquidacion[l.estado]}`} ancha>
      <Datos
        filas={[
          ['Tu aporte', formatoBs(p.capitalBs)],
          [p.utilidadBs < 0 ? 'Tu parte de la pérdida' : 'Tu parte de la utilidad', formatoBs(p.utilidadBs)],
        ]}
        total={['Te corresponde', formatoBs(p.montoBs)]}
      />
      <div className="item-cabecera">
        <span className={`chip chip-${p.estado}`}>{vigente ? textoEstadoPago[p.estado] : 'Versión reemplazada'}</span>
        {p.codigoConstancia && <span className="tenue">Constancia {p.codigoConstancia} · {formatoFecha(p.fechaPago)}</span>}
      </div>
      {l.calculo && (
        <details className="plegable">
          <summary>Ver la cuenta completa del proyecto</summary>
          <CalculoLiquidacion c={l.calculo} capitalBs={l.capitalAportadoBs} />
          <Link to={`/expedientes/${l.proyectoId}`}>Ver las facturas en el expediente</Link>
        </details>
      )}
      {p.reclamos.map((r) => (
        <Aviso key={r.id} tipo="info">
          Tu reclamo: {r.motivo}
          {r.respuesta ? ` — Respuesta (${r.estado.toLowerCase()}): ${r.respuesta}` : ' — En revisión.'}
        </Aviso>
      ))}
      {vigente && l.estado === 'EnReclamo' && <Aviso tipo="info">Hay un reclamo en revisión. Los pagos esperan hasta que se resuelva.</Aviso>}
      {p.estado === 'Conforme' && <Aviso tipo="ok">Diste tu conformidad. Se paga cuando todos respondan o termine el plazo de reclamo ({formatoFecha(l.fechaLimiteReclamo)}).</Aviso>}
      {p.motivoFallo && <Aviso>La transferencia falló: {p.motivoFallo} Corrige la cuenta y vuelve a intentarlo.</Aviso>}
      {puedeCobrar && <Cobrar p={p} alCobrar={recargar} />}
      {puedeReclamar && <Reclamar p={p} hasta={l.fechaLimiteReclamo} alReclamar={recargar} />}
    </Tarjeta>
  )
}

function Cobrar({ p, alCobrar }) {
  const [enviado, setEnviado] = useState(false)
  const f = useFormulario({ banco: p.banco ?? '', numeroCuenta: p.numeroCuenta ?? '', codigo: '' })
  async function pedir() {
    if (await f.enviar(() => api(`/liquidaciones/pagos/${p.id}/codigo`, { metodo: 'POST' }), 'Te enviamos un código a tu correo.')) setEnviado(true)
  }
  async function cobrar(e) {
    e.preventDefault()
    if (await f.enviar(() => api(`/liquidaciones/pagos/${p.id}/conformidad`, { cuerpo: f.valores }))) {
      setEnviado(false)
      alCobrar()
    }
  }
  return (
    <form onSubmit={cobrar} className="formulario panel" noValidate>
      <h2>Cobrar</h2>
      <div className="fila">
        <Campo etiqueta="Banco" error={f.error('banco')}>
          <input placeholder="Tu banco" {...f.campo('banco')} />
        </Campo>
        <Campo etiqueta="Número de cuenta" error={f.error('numeroCuenta')}>
          <input inputMode="numeric" placeholder="4010557788" {...f.campo('numeroCuenta')} />
        </Campo>
      </div>
      {enviado && (
        <Campo etiqueta="Código que llegó a tu correo" error={f.error('codigo')}>
          <input className="otp" inputMode="numeric" maxLength={6} placeholder="______" {...f.campo('codigo')} />
        </Campo>
      )}
      {enviado ? (
        <button className="boton" disabled={f.enviando || f.valores.codigo.length < 6}>
          Estoy conforme, cobrar {formatoBs(p.montoBs)}
        </button>
      ) : (
        <button type="button" className="boton" disabled={f.enviando} onClick={pedir}>
          Estoy conforme: enviarme el código
        </button>
      )}
      <AvisoFormulario f={f} />
    </form>
  )
}

function Reclamar({ p, hasta, alReclamar }) {
  const f = useFormulario({ texto: '' })
  async function enviar(e) {
    e.preventDefault()
    if (await f.enviar(() => api(`/liquidaciones/pagos/${p.id}/reclamo`, { cuerpo: f.valores }))) alReclamar()
  }
  return (
    <details className="plegable">
      <summary>No estoy conforme</summary>
      <form onSubmit={enviar} className="formulario" noValidate>
        <Campo etiqueta="Motivo del reclamo" error={f.error('texto')} ayuda={`Puedes reclamar hasta el ${formatoFecha(hasta)}. Nadie cobra mientras se revisa.`}>
          <textarea placeholder="Ej. un gasto no coincide con su comprobante" {...f.campo('texto')} />
        </Campo>
        <button className="boton boton-peligro" disabled={f.enviando}>
          Enviar reclamo
        </button>
        <AvisoFormulario f={f} />
      </form>
    </details>
  )
}
