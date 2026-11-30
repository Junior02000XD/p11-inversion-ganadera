import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { api, formatoBs, formatoDia, formatoFecha, formulario, textoEstadoIncidencia, textoEstadoReclamo } from '../../api'
import { Archivo, Aviso, AvisoFormulario, Campo, Cargando, Datos, Tarjeta, VerDocumento, useDatos, useFormulario } from '../../componentes'
import { ANALISTA, PRODUCTOR } from '../../roles'
import { useSesion } from '../../sesion'

/** RF-20 y RF-21: seguimiento de una incidencia: informe, resolución del analista y reclamo al seguro (mockup 10b). */
export default function Incidencia() {
  const { id } = useParams()
  const { usuario } = useSesion()
  const { datos: i, error, recargar } = useDatos(`/incidencias/${id}`)
  if (!i) return <Cargando titulo="Incidencia" error={error} />
  const abierta = i.estado === 'Reportada' || i.estado === 'InformeSolicitado'

  return (
    <Tarjeta titulo={`${i.tipo}: ${i.cabezasAfectadas} cabezas`} subtitulo={i.proyecto}>
      <Datos
        filas={[
          ['Estado', textoEstadoIncidencia[i.estado]],
          ['Pasó el', formatoDia(i.fechaOcurrencia)],
          ['Reportada', formatoFecha(i.fechaReporte)],
          ['Gasto extraordinario', formatoBs(i.gastoExtraordinarioBs)],
          ...(i.fechaCierre ? [['Resuelta', formatoFecha(i.fechaCierre)]] : []),
        ]}
      />
      <p>{i.descripcion}</p>
      <div className="enlaces">
        <VerDocumento id={i.evidenciaId} texto="Ver evidencia" />
        <VerDocumento id={i.certificadoId} texto="Ver certificado" />
      </div>
      {i.pedidoAnalista && <Aviso tipo="info">El analista pidió: {i.pedidoAnalista}</Aviso>}
      {i.resolucion && <Aviso tipo={i.estado === 'Validada' ? 'ok' : 'info'}>{i.resolucion}</Aviso>}
      {abierta && usuario.rol !== ANALISTA && <Certificado id={id} alGuardar={recargar} />}
      {abierta && usuario.rol !== PRODUCTOR && <Resolucion i={i} alGuardar={recargar} />}
      {i.reclamo && (
        <Aviso tipo={i.reclamo.estado === 'Pagado' ? 'ok' : 'info'}>
          Seguro ({i.reclamo.aseguradora}): {textoEstadoReclamo[i.reclamo.estado].toLowerCase()}
          {i.reclamo.montoIndemnizadoBs ? ` · ${formatoBs(i.reclamo.montoIndemnizadoBs)}` : ''}
        </Aviso>
      )}
      {i.estado === 'Validada' && !i.reclamo && usuario.rol !== PRODUCTOR && (
        <Link className="boton boton-secundario" to="/reclamos">
          Reclamar al seguro
        </Link>
      )}
    </Tarjeta>
  )
}

function Certificado({ id, alGuardar }) {
  const f = useFormulario({ archivo: null })
  return (
    <div className="formulario panel">
      <h2>Certificado veterinario</h2>
      <Campo error={f.error('archivo')} etiqueta="Obligatorio si hubo muerte o enfermedad">
        <Archivo texto="Adjuntar certificado" alElegir={(a) => f.cambiar('archivo', a)} />
      </Campo>
      <button
        className="boton"
        disabled={f.enviando || !f.valores.archivo}
        onClick={async () => (await f.enviar(() => api(`/incidencias/${id}/certificado`, { form: formulario(f.valores) }))) && alGuardar()}
      >
        Enviar certificado
      </button>
      <AvisoFormulario f={f} />
    </div>
  )
}

function Resolucion({ i, alGuardar }) {
  const f = useFormulario({ texto: '' })
  const [accion, setAccion] = useState('')
  const enviar = async (ruta, cuerpo) => {
    setAccion(ruta)
    if (await f.enviar(() => api(`/incidencias/${i.id}/${ruta}`, { cuerpo }))) alGuardar()
  }
  return (
    <div className="formulario panel">
      <h2>Revisión del analista</h2>
      <Campo etiqueta="Detalle" error={f.error('texto')} ayuda="Al validar, el gasto extraordinario sale del saldo del proyecto y se descuenta en la liquidación.">
        <textarea placeholder="Certificado conforme / Adjunta el certificado veterinario" {...f.campo('texto')} />
      </Campo>
      <div className="acciones">
        <button className="boton" disabled={f.enviando} onClick={() => enviar('resolucion', { aceptar: true, texto: f.valores.texto })}>
          Validar
        </button>
        <button className="boton boton-secundario" disabled={f.enviando} onClick={() => enviar('solicitar-informe', { texto: f.valores.texto })}>
          Pedir informe
        </button>
        <button className="boton boton-peligro" disabled={f.enviando} onClick={() => enviar('resolucion', { aceptar: false, texto: f.valores.texto })}>
          Descartar
        </button>
      </div>
      {accion && <AvisoFormulario f={f} />}
    </div>
  )
}
