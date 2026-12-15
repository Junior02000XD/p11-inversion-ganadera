import { useEffect, useState } from 'react'
import { abrirArchivo, api, formatoFecha, mensajeDe } from '../../api'
import { Aviso, Campo, Tarjeta } from '../../componentes'
import { achicarFoto } from '../../fotos'
import { ADMINISTRADOR } from '../../roles'
import { useSesion } from '../../sesion'

// Cada documento llega como { id, tipo, nombreOriginal, estado, motivo, fechaCarga }.
// estado: 'Pendiente' | 'Aprobado' | 'Rechazado'

const tipos = {
  Runsa: 'Registro RUNSA',
  TituloPropiedad: 'Título del predio',
  ContratoAlquiler: 'Contrato de alquiler',
}

// Para qué sirve cada documento del predio (se muestra como ayuda bajo «Tipo de documento»).
const ayudaTipo = {
  Runsa: 'Registro Único Nacional de Sanidad Agropecuaria, del SENASAG. Prueba que el predio y su ganado están registrados.',
  TituloPropiedad: 'Prueba que el predio es tuyo. Si lo alquilas, sube el contrato de alquiler en su lugar.',
  ContratoAlquiler: 'Si el predio no es tuyo: el contrato vigente que te permite usarlo durante todo el plazo del proyecto.',
}

/** RF-05: documentos del productor y del predio (mockup 03b). */
export default function Documentos() {
  // El administrador ve las cargas de todos los productores; subir es del productor (los documentos son de su predio).
  const esAdmin = useSesion().usuario?.rol === ADMINISTRADOR
  const [docs, setDocs] = useState(null)
  const [tipo, setTipo] = useState('Runsa')
  const [archivo, setArchivo] = useState(null)
  const [error, setError] = useState('')
  const [ok, setOk] = useState('')

  const cargar = () =>
    api('/productor/documentos')
      .then(setDocs)
      .catch((err) => setError(mensajeDe(err)))
  useEffect(() => {
    cargar()
  }, [])

  async function subir(e) {
    e.preventDefault()
    setError('')
    setOk('')
    if (!archivo) return
    const form = new FormData()
    form.append('tipo', tipo)
    form.append('archivo', archivo)
    try {
      await api('/productor/documentos', { form })
      setOk(`${tipos[tipo]} cargado. Queda pendiente de revisión.`)
      setArchivo(null)
      e.target.reset()
      await cargar()
    } catch (err) {
      setError(mensajeDe(err))
    }
  }

  const ultimo = (t) => docs?.find((d) => d.tipo === t)

  // El archivo está cifrado en el servidor; la API lo descifra solo para su dueño o un analista.
  const ver = (id) => abrirArchivo(`/productor/documentos/${id}/archivo`).catch((err) => setError(mensajeDe(err)))

  return (
    <Tarjeta titulo="Documentos del predio" subtitulo="Sin RUNSA y título o contrato aprobados, el proyecto no pasa a evaluación técnica.">
      {!esAdmin && (
        <table className="tabla">
          <tbody>
            {Object.keys(tipos).map((t) => {
              const d = ultimo(t)
              return (
                <tr key={t}>
                  <td>{tipos[t]}</td>
                  <td>
                    <span className={`chip chip-${d?.estado ?? 'Falta'}`}>{d ? d.estado : 'Falta'}</span>
                    {d?.motivo && <div className="tenue">{d.motivo}</div>}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      )}

      {!esAdmin && (
        <form onSubmit={subir} className="formulario">
          <Campo etiqueta="Tipo de documento" ayuda={ayudaTipo[tipo]}>
            <select value={tipo} onChange={(e) => setTipo(e.target.value)}>
              {Object.entries(tipos).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </select>
          </Campo>
          <Campo etiqueta="Archivo" ayuda="PDF, JPG o PNG, hasta 5 MB. Se guarda cifrado.">
            <div className={`archivo${archivo ? ' archivo-cargado' : ''}`}>
              <input type="file" accept="application/pdf,image/jpeg,image/png" required onChange={async (e) => setArchivo((await achicarFoto(e.target.files?.[0])) ?? null)} />
              <span>{archivo?.name ?? 'Elegir archivo'}</span>
            </div>
          </Campo>
          <button className="boton" disabled={!archivo}>
            Subir documento
          </button>
          <Aviso>{error}</Aviso>
          <Aviso tipo="ok">{ok}</Aviso>
        </form>
      )}

      {esAdmin && <Aviso>{error}</Aviso>}
      {docs === null && !error && <p className="cargando">Cargando…</p>}
      {docs?.length > 0 && (
        <>
          <h2>Historial de cargas</h2>
          <ul className="lista lista-compacta">
            {docs.map((d) => (
              <li key={d.id}>
                {tipos[d.tipo]} · {d.nombreOriginal}{' '}
                <span className="tenue">
                  · {formatoFecha(d.fechaCarga)} · {d.estado}
                </span>{' '}
                <button type="button" className="boton-texto" onClick={() => ver(d.id)}>
                  Ver
                </button>
              </li>
            ))}
          </ul>
        </>
      )}
    </Tarjeta>
  )
}
