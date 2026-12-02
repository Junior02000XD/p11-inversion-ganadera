import { useState } from 'react'
import { useParams } from 'react-router'
import { Archivo, Aviso, Datos, Tarjeta } from '../../componentes'

/** RF-20 y RF-21: seguimiento de una incidencia y lo que pide el analista (mockup 10b). */
export default function Incidencia() {
  const { id } = useParams()
  const [informe, setInforme] = useState(null)
  const registroLocal = JSON.parse(localStorage.getItem('p11.incidencias') ?? '[]').find((i) => i.id === id)

  if (registroLocal) {
    return (
      <Tarjeta titulo={`Incidencia ${registroLocal.tipo}`} subtitulo="Engorde Chiquitania 2026">
        <Datos filas={[
          ['Estado', 'Pendiente (guardada en este navegador)'],
          ['Detalle', registroLocal.detalle || 'Sin descripción'],
          ['Cabezas afectadas', String(registroLocal.cabezas)],
          ['Registrada', new Date(registroLocal.fecha).toLocaleString('es-BO')],
          ['Ubicación GPS', registroLocal.ubicacion ? `${registroLocal.ubicacion.latitud.toFixed(5)}, ${registroLocal.ubicacion.longitud.toFixed(5)} (±${registroLocal.ubicacion.precisionMetros} m)` : 'No capturada'],
        ]} />
        {registroLocal.fotoData && <img src={registroLocal.fotoData} alt={`Evidencia de ${registroLocal.tipo}`} style={{ maxWidth: 'min(100%, 420px)', borderRadius: 8 }} />}
        <Aviso tipo="info">El reporte y la evidencia están guardados localmente. El seguimiento central todavía no está conectado a una API.</Aviso>
      </Tarjeta>
    )
  }

  return (
    <Tarjeta titulo={`Incidencia #${id}`} subtitulo="Engorde Chiquitania 2026">
      <Datos
        filas={[
          ['Tipo', 'Mortalidad · 2 cabezas'],
          ['Estado', informe ? 'Informe recibido' : 'En evaluación'],
          ['Registrada', '12/10/2026'],
        ]}
      />
      <Aviso tipo="info">Analista: solicita informe veterinario.</Aviso>
      <div className="formulario">
        <Archivo texto="Adjuntar informe" alElegir={setInforme} />
        {informe && <Aviso tipo="ok">Informe enviado al analista.</Aviso>}
      </div>
      <p className="nota">Si aplica, se tramita el reclamo a la aseguradora.</p>
    </Tarjeta>
  )
}
