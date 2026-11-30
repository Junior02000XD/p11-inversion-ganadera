import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { api, formulario, hoy } from '../../api'
import { proyectosEnEjecucion } from '../../colaAvances'
import { Archivo, AvisoFormulario, Campo, Cargando, Tarjeta, Vacio, useFormulario } from '../../componentes'

/** RF-20: el productor reporta mortalidad, enfermedad, robo o clima, con evidencia (mockup 10a). */
export default function NuevaIncidencia() {
  const navegar = useNavigate()
  const [proyectos, setProyectos] = useState(null)
  const [proyectoId, setProyectoId] = useState('')
  const f = useFormulario({ tipo: 'Mortalidad', fechaOcurrencia: hoy(), cabezasAfectadas: '', descripcion: '', gastoExtraordinarioBs: '', evidencia: null })

  useEffect(() => {
    proyectosEnEjecucion().then((lista) => {
      setProyectos(lista)
      setProyectoId(lista[0]?.id ?? '')
    })
  }, [])
  if (!proyectos) return <Cargando titulo="Nueva incidencia" />
  if (proyectos.length === 0)
    return (
      <Tarjeta titulo="Nueva incidencia">
        <Vacio>No hay proyectos en ejecución.</Vacio>
      </Tarjeta>
    )

  async function enviar(e) {
    e.preventDefault()
    const r = await f.enviar(() => api(`/incidencias/${proyectoId}`, { form: formulario(f.valores) }))
    if (r) navegar(`/incidencias/${r.id}`)
  }

  return (
    <Tarjeta titulo="Nueva incidencia" subtitulo="Los inversionistas reciben el aviso apenas la envías.">
      <form onSubmit={enviar} className="formulario" noValidate>
        <Campo etiqueta="Proyecto">
          <select value={proyectoId} onChange={(e) => setProyectoId(e.target.value)}>
            {proyectos.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre}
              </option>
            ))}
          </select>
        </Campo>
        <div className="fila">
          <Campo etiqueta="Tipo" error={f.error('tipo')}>
            <select {...f.campo('tipo')}>
              {['Mortalidad', 'Enfermedad', 'Robo', 'Clima'].map((t) => (
                <option key={t}>{t}</option>
              ))}
            </select>
          </Campo>
          <Campo etiqueta="Cuándo pasó" error={f.error('fechaOcurrencia')}>
            <input type="date" max={hoy()} {...f.campo('fechaOcurrencia')} />
          </Campo>
        </div>
        <div className="fila">
          <Campo etiqueta="Cabezas afectadas" error={f.error('cabezasAfectadas')}>
            <input type="number" min="0" placeholder="1" {...f.campo('cabezasAfectadas')} />
          </Campo>
          <Campo etiqueta="Gasto extraordinario (Bs)" error={f.error('gastoExtraordinarioBs')} ayuda="Veterinario, medicinas, retiro. Si no hubo, déjalo vacío.">
            <input type="number" min="0" step="any" placeholder="800" {...f.campo('gastoExtraordinarioBs')} />
          </Campo>
        </div>
        <Campo etiqueta="Qué pasó" error={f.error('descripcion')}>
          <textarea placeholder="Un animal amaneció muerto en el potrero norte" {...f.campo('descripcion')} />
        </Campo>
        <Campo etiqueta="Foto de evidencia" error={f.error('evidencia')}>
          <Archivo texto="Tomar o elegir foto" accept="image/jpeg,image/png" alElegir={(a) => f.cambiar('evidencia', a)} />
        </Campo>
        <button className="boton" disabled={f.enviando}>
          Enviar reporte
        </button>
        <AvisoFormulario f={f} />
      </form>
    </Tarjeta>
  )
}
