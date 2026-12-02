import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import { api, formatoBs, formatoDia, formatoFecha, formatoPct, hoy, mensajeDe, textoEstadoProyecto, textoLinea } from '../../api'
import { Aviso, Campo, Datos, Tarjeta } from '../../componentes'

// GET /analista/proyectos/:id → { proyecto, productor, correoProductor, historial: [{ estadoAnterior, estadoNuevo, accion, responsable, motivo, fecha }] }
// POST /analista/proyectos/:id/decision { decision: 'Aprobar' | 'Observar' | 'Rechazar', observaciones,
//   y para aprobar: nivelRiesgo, riesgos, rendimientoPct, costosPct, mortalidadPct, variacionPct }
// Si el estado del proyecto no admite la decisión, o falta algún dato para publicar, la API responde 409.

// RF-09: checklist de la visita. Para aprobar tienen que estar todos (la API lo exige y lo guarda).
const puntos = [
  ['predioCoincide', 'El predio coincide con los documentos (RUNSA y título o contrato)'],
  ['aguaSuficiente', 'Hay agua todo el año'],
  ['pasturaSuficiente', 'Alcanza la pastura o el alimento para la cantidad de animales'],
  ['infraestructuraAdecuada', 'Corrales, alambrado e instalaciones en buen estado'],
  ['sanidadVigente', 'Vacunas y sanidad al día'],
]

// RF-10: supuestos del escenario esperado. El simulador (RF-12) arma con ellos los tres escenarios.
const supuestos = [
  { clave: 'rendimientoPct', etiqueta: 'Rendimiento esperado (%)', ayuda: 'Ganancia bruta sobre lo invertido, en todo el plazo.', placeholder: '22' },
  {
    clave: 'costosPct',
    etiqueta: 'Costos (%)',
    ayuda: 'Gastos del ciclo como parte de lo invertido, sin la comisión. Sirven de guía los costos estimados de la ficha.',
    placeholder: '8',
  },
  {
    clave: 'mortalidadPct',
    etiqueta: 'Pérdida por mortalidad (%)',
    ayuda: 'Parte del valor que se pierde por animales que mueren o se enferman.',
    placeholder: '2',
  },
  { clave: 'variacionPct', etiqueta: 'Variación entre escenarios (%)', ayuda: 'Cuánto baja (pesimista) o sube (optimista) el rendimiento.', placeholder: '8' },
]

const textoDecision = { Aprobar: 'quedó publicado', Observar: 'volvió al productor con observaciones', Rechazar: 'quedó rechazado' }

const numero = (texto) => (texto === '' ? null : Number(texto))

/** RF-08, RF-09 y RF-10: checklist técnico y decisión; sin riesgos ni supuestos de los escenarios no se publica (mockup 04b). */
export default function EvaluarProyecto() {
  const { id } = useParams()
  const navegar = useNavigate()
  const [datos, setDatos] = useState(null)
  const [marcados, setMarcados] = useState([])
  const [fechaVisita, setFechaVisita] = useState('')
  const [observaciones, setObservaciones] = useState('')
  const [nivelRiesgo, setNivelRiesgo] = useState('')
  const [riesgos, setRiesgos] = useState('')
  const [valores, setValores] = useState({ rendimientoPct: '', costosPct: '', mortalidadPct: '', variacionPct: '' })
  const [error, setError] = useState('')
  const [enviando, setEnviando] = useState(false)

  useEffect(() => {
    api(`/analista/proyectos/${id}`)
      .then(setDatos)
      .catch((err) => setError(mensajeDe(err)))
  }, [id])

  const marcar = (punto) =>
    setMarcados(marcados.includes(punto) ? marcados.filter((m) => m !== punto) : [...marcados, punto])

  async function decidir(decision) {
    setError('')
    setEnviando(true)
    try {
      await api(`/analista/proyectos/${id}/decision`, {
        cuerpo: {
          decision,
          fechaVisita: fechaVisita || null,
          ...Object.fromEntries(puntos.map(([clave]) => [clave, marcados.includes(clave)])),
          observaciones,
          nivelRiesgo: nivelRiesgo || null,
          riesgos,
          rendimientoPct: numero(valores.rendimientoPct),
          costosPct: numero(valores.costosPct),
          mortalidadPct: numero(valores.mortalidadPct),
          variacionPct: numero(valores.variacionPct),
        },
      })
      navegar('/evaluacion', { state: { decision: `«${datos.proyecto.nombre}» ${textoDecision[decision]}.` } })
    } catch (err) {
      setError(mensajeDe(err))
    } finally {
      setEnviando(false)
    }
  }

  if (!datos) return <Tarjeta titulo="Evaluación técnica">{error ? <Aviso>{error}</Aviso> : <p className="tenue">Cargando…</p>}</Tarjeta>

  const p = datos.proyecto
  const filas = [
    ['Estado', textoEstadoProyecto[p.estado]],
    ['Línea', textoLinea(p.linea)],
    ['Ubicación', p.ubicacion],
    ['Monto requerido', formatoBs(p.montoRequeridoBs)],
    ['Mínimo para arrancar (RF-17)', formatoBs(p.financiamientoMinimoBs)],
    ['Inversión mínima por persona', formatoBs(p.inversionMinimaBs)],
    ['Parte del productor', `${formatoPct(p.participacionProductorPct)} de la utilidad`],
    ['Plazo', `${p.plazoMeses} meses`],
    ...(p.linea === 'Lecheria'
      ? [
          ['Vacas en ordeño', p.vacasEnOrdeno],
          ['Litros por día', p.litrosPorDia],
          ['Precio del litro', formatoBs(p.precioLitroBs)],
        ]
      : [
          ['Cabezas', p.cantidadAnimales],
          ['Peso inicial → meta', `${p.pesoInicialKg} → ${p.pesoMetaKg} kg`],
          ['Costos estimados del ciclo (los declara el productor)', formatoBs(p.costosEstimadosBs)],
          ['Queda para comprar', `${formatoBs((p.montoRequeridoBs - p.costosEstimadosBs) / p.cantidadAnimales)} por cabeza (≈ ${formatoBs((p.montoRequeridoBs - p.costosEstimadosBs) / (p.cantidadAnimales * p.pesoInicialKg))} por kg)`],
        ]),
  ]

  return (
    <Tarjeta titulo={`Evaluación técnica: ${p.nombre}`} subtitulo={`Productor: ${datos.productor} (${datos.correoProductor})`}>
      <Datos filas={filas} />
      <div className="formulario">
        <h2>Visita técnica</h2>
        <Campo etiqueta="Fecha de la visita" ayuda="Queda guardada con el checklist y tu decisión. Sin visita no se aprueba.">
          <input type="date" max={hoy()} value={fechaVisita} onChange={(e) => setFechaVisita(e.target.value)} />
        </Campo>
        {puntos.map(([clave, texto]) => (
          <label key={clave} className="casilla">
            <input type="checkbox" checked={marcados.includes(clave)} onChange={() => marcar(clave)} />
            {texto}
          </label>
        ))}
        <h2>Para publicar: riesgos y escenarios</h2>
        <Campo etiqueta="Nivel de riesgo" ayuda="Lo ve el inversionista en el catálogo. Bajo: ganado sano, predio en regla y supuestos conservadores. Medio: algún factor que vigilar (clima, precio). Alto: varios factores o poca experiencia del productor.">
          <select value={nivelRiesgo} onChange={(e) => setNivelRiesgo(e.target.value)}>
            <option value="">Elegir…</option>
            <option value="Bajo">Bajo</option>
            <option value="Medio">Medio</option>
            <option value="Alto">Alto</option>
          </select>
        </Campo>
        <Campo etiqueta="Riesgos del proyecto" ayuda="Los lee el inversionista antes de invertir y van en el contrato.">
          <textarea placeholder="Mortalidad, enfermedades o caída del precio de venta." value={riesgos} onChange={(e) => setRiesgos(e.target.value)} />
        </Campo>
        <div className="filtros">
          {supuestos.map((s) => (
            <Campo key={s.clave} etiqueta={s.etiqueta} ayuda={s.ayuda}>
              <input
                type="number"
                step="0.1"
                placeholder={s.placeholder}
                value={valores[s.clave]}
                onChange={(e) => setValores({ ...valores, [s.clave]: e.target.value })}
              />
            </Campo>
          ))}
        </div>
        <Campo etiqueta="Observaciones" ayuda="Obligatorias para observar o rechazar; le llegan al productor por correo.">
          <textarea placeholder="Falta detallar la alimentación" value={observaciones} onChange={(e) => setObservaciones(e.target.value)} />
        </Campo>
        <button className="boton" disabled={enviando} onClick={() => decidir('Aprobar')}>
          Aprobar y publicar
        </button>
        <button className="boton boton-secundario" disabled={enviando} onClick={() => decidir('Observar')}>
          Observar
        </button>
        <button className="boton boton-peligro" disabled={enviando} onClick={() => decidir('Rechazar')}>
          Rechazar
        </button>
        <Aviso>{error}</Aviso>
      </div>

      {datos.evaluaciones.length > 0 && (
        <>
          <h2>Evaluaciones anteriores</h2>
          <ol className="historial">
            {datos.evaluaciones.map((e) => (
              <li key={e.fechaRegistro}>
                <strong>{e.resultado}</strong> <span className="tenue">· visita {formatoDia(e.fechaVisita)} · {e.correoAnalista}</span>
                <div className="tenue">{puntos.filter(([c]) => !e[c]).map(([, t]) => `Faltó: ${t}`).join('. ') || 'Checklist completo.'} {e.observaciones}</div>
              </li>
            ))}
          </ol>
        </>
      )}

      {datos.historial.length > 0 && (
        <>
          <h2>Historial</h2>
          <ol className="historial">
            {datos.historial.map((h, i) => (
              <li key={i}>
                <div>
                  <strong>{h.accion}</strong> → {textoEstadoProyecto[h.estadoNuevo]} <span className="tenue">· {formatoFecha(h.fecha)}</span>
                </div>
                <div className="tenue">
                  {h.motivo} — {h.responsable}
                </div>
              </li>
            ))}
          </ol>
        </>
      )}
    </Tarjeta>
  )
}
