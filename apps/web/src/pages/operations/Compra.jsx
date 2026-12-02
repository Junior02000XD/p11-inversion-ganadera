import { Link } from 'react-router'
import { useState } from 'react'
import { api, formatoBs, formatoDia, formatoNumero, formulario, hoy } from '../../api'
import { Archivo, AvisoFormulario, Campo, Cargando, Cifras, Tarjeta, Vacio, VerDocumento, useDatos, useFormulario } from '../../componentes'

// GET /compras → proyectos financiados con su saldo y sus lotes · POST /compras/:proyectoId/lotes (formulario con la factura)

/** CU «Registrar compra del ganado» (RNF-11): con la ronda financiada se compra con el saldo del proyecto (mockup 09a). */
export default function Compra() {
  const { datos, error, recargar } = useDatos('/compras')
  if (!datos) return <Cargando titulo="Registrar compra" error={error} />
  if (datos.length === 0)
    return (
      <Tarjeta titulo="Registrar compra">
        <Vacio>No hay proyectos esperando compra. Aparecen acá cuando su ronda cierra financiada.</Vacio>
      </Tarjeta>
    )
  return (
    <div className="pila">
      {datos.map((d) => (
        <CompraProyecto key={d.proyecto.id} datos={d} alGuardar={recargar} />
      ))}
    </div>
  )
}

function CompraProyecto({ datos, alGuardar }) {
  const [clave, setClave] = useState(0) // reinicia el selector de archivo después de guardar
  const f = useFormulario({ fechaCompra: hoy(), proveedor: '', cantidadCabezas: '', pesoPromedioKg: '', costoTotalBs: '', caravanas: '', factura: null })

  async function guardar(e) {
    e.preventDefault()
    const ok = await f.enviar(() => api(`/compras/${datos.proyecto.id}/lotes`, { form: formulario(f.valores) }), 'Compra registrada. Sigue el traslado con su guía GMA.')
    if (!ok) return
    f.limpiar()
    setClave(clave + 1)
    alGuardar()
  }

  return (
    <Tarjeta titulo={datos.proyecto.nombre} subtitulo={datos.proyecto.ubicacion} ancha>
      <Cifras
        items={[
          ['Saldo disponible', formatoBs(datos.saldoBs)],
          ['Cabezas compradas', datos.lotes.reduce((n, l) => n + l.cantidadCabezas, 0)],
          ['En el predio', datos.existencias.vivas],
        ]}
      />
      {datos.lotes.length > 0 && (
        <ul className="lista">
          {datos.lotes.map((l) => (
            <li key={l.id} className="item">
              <div className="item-cabecera">
                <strong>
                  {l.cantidadCabezas} cabezas de {formatoNumero(l.pesoPromedioKg)} kg
                </strong>
                <span>{formatoBs(l.costoTotalBs)}</span>
              </div>
              <div className="tenue">
                {formatoDia(l.fechaCompra)} · {l.proveedor} · caravanas {l.caravanas}
              </div>
              <VerDocumento id={l.facturaId} texto="Ver factura" />
            </li>
          ))}
        </ul>
      )}
      <form onSubmit={guardar} className="formulario" noValidate>
        <h2>Nueva compra</h2>
        <div className="rejilla">
          <Campo etiqueta="Fecha" error={f.error('fechaCompra')}>
            <input type="date" max={hoy()} {...f.campo('fechaCompra')} />
          </Campo>
          <Campo etiqueta="Proveedor" error={f.error('proveedor')}>
            <input placeholder="Hacienda San Antonio" {...f.campo('proveedor')} />
          </Campo>
          <Campo etiqueta="Cabezas" error={f.error('cantidadCabezas')}>
            <input type="number" min="1" placeholder="40" {...f.campo('cantidadCabezas')} />
          </Campo>
          <Campo etiqueta="Peso promedio (kg)" error={f.error('pesoPromedioKg')}>
            <input type="number" min="1" step="any" placeholder="200" {...f.campo('pesoPromedioKg')} />
          </Campo>
          <Campo etiqueta="Costo total (Bs)" error={f.error('costoTotalBs')} ayuda={precioKg(f.valores)}>
            <input type="number" min="0" step="any" placeholder="160000" {...f.campo('costoTotalBs')} />
          </Campo>
          <Campo etiqueta="Caravanas" error={f.error('caravanas')} ayuda="Los aretes que identifican a los animales.">
            <input placeholder="SA-101 a SA-140" {...f.campo('caravanas')} />
          </Campo>
        </div>
        <Campo etiqueta="Factura de compra" error={f.error('factura')}>
          <Archivo key={clave} texto="Adjuntar factura (PDF, JPG o PNG)" alElegir={(a) => f.cambiar('factura', a)} />
        </Campo>
        <button className="boton" disabled={f.enviando}>
          Guardar compra
        </button>
        <AvisoFormulario f={f} />
        {datos.lotes.some((l) => !l.trasladoCompleto) && (
          <Link className="boton boton-secundario" to="/traslado">
            Registrar traslado
          </Link>
        )}
      </form>
    </Tarjeta>
  )
}

const precioKg = ({ cantidadCabezas: n, pesoPromedioKg: kg, costoTotalBs: bs }) =>
  n > 0 && kg > 0 && bs > 0 ? `Equivale a ${formatoBs(bs / (n * kg))} por kg vivo.` : 'No puede superar el saldo disponible.'
