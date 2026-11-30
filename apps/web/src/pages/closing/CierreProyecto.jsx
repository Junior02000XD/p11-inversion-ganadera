import { useState } from 'react'
import { api, formatoBs, formatoDia, formatoNumero, formulario, hoy, mensajeDe, textoCategoria, textoEstadoProyecto } from '../../api'
import { Archivo, Aviso, AvisoFormulario, Campo, Cargando, Cifras, Tarjeta, Vacio, VerDocumento, useDatos, useFormulario } from '../../componentes'

// GET /cuentas → [{ proyecto, saldoBs, existencias, pendienteParaVender, observaciones, ventas, gastos }]

/** RF-23, parte del productor: gastos y ventas con comprobante, y cierre del ciclo (mockup 12a). */
export default function CierreProyecto() {
  const { datos, error, recargar } = useDatos('/cuentas')
  if (!datos) return <Cargando titulo="Cuentas del proyecto" error={error} />
  if (datos.length === 0)
    return (
      <Tarjeta titulo="Cuentas del proyecto">
        <Vacio>No tienes proyectos en ejecución. Acá vas a cargar los gastos y las ventas.</Vacio>
      </Tarjeta>
    )
  return (
    <div className="pila">
      {datos.map((d) => (
        <Cuentas key={d.proyecto.id} d={d} recargar={recargar} />
      ))}
    </div>
  )
}

function Cuentas({ d, recargar }) {
  const [error, setError] = useState('')
  const abierto = d.proyecto.estado === 'EnEjecucion'
  const vigentes = (lista) => lista.filter((x) => !x.fechaAnulacion).reduce((t, x) => t + x.montoBs, 0)

  async function cerrar() {
    try {
      await api(`/cuentas/${d.proyecto.id}/cerrar-ciclo`, { metodo: 'POST' })
      setError('')
      recargar()
    } catch (err) {
      setError(mensajeDe(err))
    }
  }
  async function anular(tipo, id) {
    const texto = window.prompt('Motivo de la anulación (queda registrado):')
    if (!texto?.trim()) return
    try {
      await api(`/cuentas/${d.proyecto.id}/${tipo}/${id}/anular`, { cuerpo: { texto } })
      setError('')
      recargar()
    } catch (err) {
      setError(mensajeDe(err))
    }
  }

  return (
    <Tarjeta titulo={d.proyecto.nombre} subtitulo={textoEstadoProyecto[d.proyecto.estado]} ancha>
      <Cifras
        items={[
          ['Saldo del proyecto', formatoBs(d.saldoBs)],
          ['Gastos', formatoBs(vigentes(d.gastos))],
          ['Ventas', formatoBs(vigentes(d.ventas))],
          ['Cabezas vivas', d.existencias.vivas],
        ]}
      />
      {d.observaciones && <Aviso tipo="info">El analista devolvió las cuentas: {d.observaciones}</Aviso>}
      <Movimientos titulo="Gastos" lista={d.gastos} abierto={abierto} alAnular={(id) => anular('gastos', id)} texto={(g) => `${textoCategoria[g.categoria]}: ${g.descripcion}`} documento={(g) => g.comprobanteId} />
      <Movimientos titulo="Ventas" lista={d.ventas} abierto={abierto} alAnular={(id) => anular('ventas', id)} texto={(v) => `${formatoNumero(v.cantidad)} ${v.tipo === 'Leche' ? 'litros' : 'cabezas'} a ${v.comprador} (factura ${v.numeroFactura})`} documento={(v) => v.facturaId} />
      {abierto && (
        <>
          <NuevoGasto id={d.proyecto.id} alGuardar={recargar} />
          <NuevaVenta id={d.proyecto.id} lecheria={d.proyecto.linea === 'Lecheria'} vivas={d.existencias.vivas} alGuardar={recargar} />
          <div className="formulario panel">
            <h2>Cerrar el ciclo</h2>
            {d.pendienteParaVender ? <Aviso tipo="info">Todavía no: {d.pendienteParaVender}</Aviso> : <Aviso tipo="ok">Todo está vendido o justificado. Puedes entregar las cuentas.</Aviso>}
            <button className="boton" disabled={Boolean(d.pendienteParaVender)} onClick={cerrar}>
              Entregar cuentas para liquidar
            </button>
          </div>
        </>
      )}
      <Aviso>{error}</Aviso>
    </Tarjeta>
  )
}

function Movimientos({ titulo, lista, abierto, alAnular, texto, documento }) {
  if (lista.length === 0) return null
  return (
    <>
      <h2>{titulo}</h2>
      <div className="tabla-scroll">
        <table className="tabla">
          <tbody>
            {lista.map((x) => (
              <tr key={x.id} className={x.fechaAnulacion ? 'anulado' : ''}>
                <td>{formatoDia(x.fecha)}</td>
                <td>
                  {texto(x)}
                  {x.fechaAnulacion && <div className="tenue">Anulado: {x.motivoAnulacion}</div>}
                </td>
                <td className="numero">{formatoBs(x.montoBs)}</td>
                <td>
                  <VerDocumento id={documento(x)} texto="Ver" />{' '}
                  {abierto && !x.fechaAnulacion && (
                    <button className="boton-texto" onClick={() => alAnular(x.id)}>
                      Anular
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

function NuevoGasto({ id, alGuardar }) {
  const [clave, setClave] = useState(0)
  const f = useFormulario({ categoria: 'Alimentacion', fecha: hoy(), descripcion: '', montoBs: '', comprobante: null })
  async function guardar(e) {
    e.preventDefault()
    if (!(await f.enviar(() => api(`/cuentas/${id}/gastos`, { form: formulario(f.valores) }), 'Gasto registrado.'))) return
    f.limpiar()
    setClave(clave + 1)
    alGuardar()
  }
  return (
    <details className="plegable">
      <summary>Registrar gasto</summary>
      <form onSubmit={guardar} className="formulario" noValidate>
        <div className="rejilla">
          <Campo etiqueta="Categoría" error={f.error('categoria')}>
            <select {...f.campo('categoria')}>
              {Object.entries(textoCategoria).map(([v, t]) => (
                <option key={v} value={v}>
                  {t}
                </option>
              ))}
            </select>
          </Campo>
          <Campo etiqueta="Fecha" error={f.error('fecha')}>
            <input type="date" max={hoy()} {...f.campo('fecha')} />
          </Campo>
          <Campo etiqueta="Descripción" error={f.error('descripcion')}>
            <input placeholder="Silo de maíz" {...f.campo('descripcion')} />
          </Campo>
          <Campo etiqueta="Monto (Bs)" error={f.error('montoBs')}>
            <input type="number" min="0" step="any" {...f.campo('montoBs')} />
          </Campo>
        </div>
        <Campo etiqueta="Comprobante" error={f.error('comprobante')}>
          <Archivo key={clave} texto="Adjuntar (PDF, JPG o PNG)" alElegir={(a) => f.cambiar('comprobante', a)} />
        </Campo>
        <button className="boton" disabled={f.enviando}>
          Guardar gasto
        </button>
        <AvisoFormulario f={f} />
      </form>
    </details>
  )
}

function NuevaVenta({ id, lecheria, vivas, alGuardar }) {
  const [clave, setClave] = useState(0)
  const f = useFormulario({ tipo: lecheria ? 'Leche' : 'Ganado', fecha: hoy(), comprador: '', cantidad: '', montoBs: '', numeroFactura: '', factura: null })
  async function guardar(e) {
    e.preventDefault()
    if (!(await f.enviar(() => api(`/cuentas/${id}/ventas`, { form: formulario(f.valores) }), 'Venta registrada.'))) return
    f.limpiar()
    setClave(clave + 1)
    alGuardar()
  }
  return (
    <details className="plegable">
      <summary>Registrar venta</summary>
      <form onSubmit={guardar} className="formulario" noValidate>
        <div className="rejilla">
          <Campo etiqueta="Se vendió" error={f.error('tipo')}>
            <select {...f.campo('tipo')}>
              <option value="Ganado">Ganado</option>
              {lecheria && <option value="Leche">Leche</option>}
            </select>
          </Campo>
          <Campo etiqueta="Fecha" error={f.error('fecha')}>
            <input type="date" max={hoy()} {...f.campo('fecha')} />
          </Campo>
          <Campo etiqueta="Comprador" error={f.error('comprador')}>
            <input placeholder="Frigorífico o planta" {...f.campo('comprador')} />
          </Campo>
          <Campo etiqueta={f.valores.tipo === 'Leche' ? 'Litros' : 'Cabezas'} error={f.error('cantidad')} ayuda={f.valores.tipo === 'Leche' ? undefined : `Hay ${vivas} en el predio.`}>
            <input type="number" min="0" step="any" {...f.campo('cantidad')} />
          </Campo>
          <Campo etiqueta="Monto de la factura (Bs)" error={f.error('montoBs')}>
            <input type="number" min="0" step="any" {...f.campo('montoBs')} />
          </Campo>
          <Campo etiqueta="N.º de factura" error={f.error('numeroFactura')}>
            <input placeholder="F-1042" {...f.campo('numeroFactura')} />
          </Campo>
        </div>
        <Campo etiqueta="Factura de venta" error={f.error('factura')}>
          <Archivo key={clave} texto="Adjuntar (PDF, JPG o PNG)" alElegir={(a) => f.cambiar('factura', a)} />
        </Campo>
        <button className="boton" disabled={f.enviando}>
          Guardar venta
        </button>
        <AvisoFormulario f={f} />
      </form>
    </details>
  )
}
