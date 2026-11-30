import { useState } from 'react'
import { api, formatoDia, formulario, hoy, mensajeDe } from '../../api'
import { Archivo, Aviso, AvisoFormulario, Campo, Cargando, Tarjeta, Vacio, VerDocumento, useDatos, useFormulario } from '../../componentes'

/** CU «Registrar traslado del ganado» (RNF-11): cada viaje con su Guía de Movimiento Animal de SENASAG (mockup 09b). */
export default function Traslado() {
  const { datos, error, recargar } = useDatos('/compras')
  if (!datos) return <Cargando titulo="Registrar traslado" error={error} />
  const conCompras = datos.filter((d) => d.lotes.length > 0)
  if (conCompras.length === 0)
    return (
      <Tarjeta titulo="Registrar traslado">
        <Vacio>No hay compras por trasladar. Primero registra la compra del ganado.</Vacio>
      </Tarjeta>
    )
  return (
    <div className="pila">
      {conCompras.map((d) => (
        <TrasladoProyecto key={d.proyecto.id} datos={d} alGuardar={recargar} />
      ))}
    </div>
  )
}

function TrasladoProyecto({ datos, alGuardar }) {
  const pendiente = datos.lotes.find((l) => !l.trasladoCompleto)
  const [aviso, setAviso] = useState(null)

  async function iniciar() {
    try {
      await api(`/compras/${datos.proyecto.id}/iniciar`, { metodo: 'POST' })
      alGuardar()
    } catch (err) {
      setAviso(mensajeDe(err))
    }
  }

  return (
    <Tarjeta titulo={datos.proyecto.nombre} subtitulo={datos.proyecto.ubicacion} ancha>
      <ul className="lista">
        {datos.lotes.map((l) => (
          <li key={l.id} className="item">
            <div className="item-cabecera">
              <strong>
                {l.proveedor} · {l.cantidadCabezas} cabezas
              </strong>
              <span className={`chip chip-${l.trasladoCompleto ? 'Aprobado' : 'Pendiente'}`}>
                {l.cabezasDespachadas} de {l.cantidadCabezas} trasladadas
              </span>
            </div>
            {l.traslados.map((t) => (
              <div key={t.id} className="tenue">
                Guía {t.numeroGuia} · {t.origen} → {t.destino} · llegaron {t.cabezasRecibidas} de {t.cabezasEnviadas} el {formatoDia(t.fechaLlegada)}{' '}
                <VerDocumento id={t.guiaDocumentoId} texto="Ver guía" />
              </div>
            ))}
          </li>
        ))}
      </ul>
      {pendiente ? (
        <FormularioTraslado key={`${pendiente.id}-${pendiente.cabezasDespachadas}`} lote={pendiente} destino={datos.proyecto.ubicacion} alGuardar={alGuardar} />
      ) : (
        <div className="menu">
          <Aviso tipo="ok">Todo el ganado comprado llegó al predio ({datos.existencias.vivas} cabezas).</Aviso>
          <button className="boton" onClick={iniciar}>
            Iniciar la ejecución
          </button>
          <Aviso>{aviso}</Aviso>
          <p className="nota">Desde ese momento el productor registra avances, gastos e incidencias.</p>
        </div>
      )}
    </Tarjeta>
  )
}

function FormularioTraslado({ lote, destino, alGuardar }) {
  const faltan = lote.cantidadCabezas - lote.cabezasDespachadas
  const f = useFormulario({
    numeroGuia: '', fechaEmisionGuia: '', fechaVencimientoGuia: '', origen: lote.proveedor, destino,
    fechaSalida: '', fechaLlegada: '', cabezasEnviadas: String(faltan), cabezasRecibidas: String(faltan), guia: null,
  })

  async function guardar(e) {
    e.preventDefault()
    if (await f.enviar(() => api(`/compras/lotes/${lote.id}/traslados`, { form: formulario(f.valores) }))) alGuardar()
  }

  return (
    <form onSubmit={guardar} className="formulario" noValidate>
      <h2>Trasladar lo de {lote.proveedor}</h2>
      <div className="rejilla">
        <Campo etiqueta="N.º de guía GMA" error={f.error('numeroGuia')}>
          <input placeholder="GMA-000123" {...f.campo('numeroGuia')} />
        </Campo>
        <Campo etiqueta="Guía emitida el" error={f.error('fechaEmisionGuia')}>
          <input type="date" {...f.campo('fechaEmisionGuia')} />
        </Campo>
        <Campo etiqueta="Guía vale hasta" error={f.error('fechaVencimientoGuia')} ayuda="El día de la salida tiene que estar vigente.">
          <input type="date" {...f.campo('fechaVencimientoGuia')} />
        </Campo>
        <Campo etiqueta="Origen" error={f.error('origen')}>
          <input {...f.campo('origen')} />
        </Campo>
        <Campo etiqueta="Destino" error={f.error('destino')}>
          <input {...f.campo('destino')} />
        </Campo>
        <Campo etiqueta="Salida" error={f.error('fechaSalida')}>
          <input type="date" max={hoy()} {...f.campo('fechaSalida')} />
        </Campo>
        <Campo etiqueta="Llegada" error={f.error('fechaLlegada')}>
          <input type="date" max={hoy()} {...f.campo('fechaLlegada')} />
        </Campo>
        <Campo etiqueta="Cabezas enviadas" error={f.error('cabezasEnviadas')} ayuda={`Quedan ${faltan} por trasladar.`}>
          <input type="number" min="1" {...f.campo('cabezasEnviadas')} />
        </Campo>
        <Campo etiqueta="Cabezas recibidas" error={f.error('cabezasRecibidas')}>
          <input type="number" min="0" {...f.campo('cabezasRecibidas')} />
        </Campo>
      </div>
      <Campo etiqueta="Guía escaneada" error={f.error('guia')}>
        <Archivo texto="Adjuntar guía (PDF, JPG o PNG)" alElegir={(a) => f.cambiar('guia', a)} />
      </Campo>
      <button className="boton" disabled={f.enviando}>
        Confirmar traslado
      </button>
      <AvisoFormulario f={f} />
    </form>
  )
}
