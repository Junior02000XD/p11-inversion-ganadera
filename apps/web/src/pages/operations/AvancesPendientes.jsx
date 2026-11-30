import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router'
import { formatoFecha } from '../../api'
import { descartarDeLaCola, listarCola, sincronizar } from '../../colaAvances'
import { Aviso, Tarjeta, Vacio } from '../../componentes'
import { useSesion } from '../../sesion'

const chip = { Pendiente: 'Pendiente', Enviado: 'Aprobado', Rechazado: 'Rechazado' }

/** RNF-04: los avances guardados en este equipo y su envío al recuperar señal (mockup 08b). */
export default function AvancesPendientes() {
  const { usuario } = useSesion()
  const [avances, setAvances] = useState([])
  const [enviando, setEnviando] = useState(false)
  const cargar = useCallback(() => listarCola(usuario.id).then(setAvances), [usuario.id])

  useEffect(() => {
    cargar()
    window.addEventListener('cola-avances', cargar)
    return () => window.removeEventListener('cola-avances', cargar)
  }, [cargar])

  const pendientes = avances.filter((a) => a.estado !== 'Enviado').length

  async function enviar() {
    setEnviando(true)
    await sincronizar(usuario.id)
    setEnviando(false)
  }

  return (
    <Tarjeta titulo="Avances de este equipo" subtitulo="Lo pendiente se envía solo cuando vuelve la señal.">
      {avances.length === 0 && <Vacio>No hay avances guardados en este equipo.</Vacio>}
      <ul className="lista">
        {avances.map((a) => (
          <li key={a.id} className="item">
            <div className="item-cabecera">
              <strong>{a.proyecto}</strong>
              <span className={`chip chip-${chip[a.estado]}`}>{a.estado}</span>
            </div>
            <div className="tenue">
              {formatoFecha(a.datos.fechaMedicion)} · {a.datos.cabezasVivas} cabezas · {a.datos.pesoPromedioKg ? `${a.datos.pesoPromedioKg} kg` : `${a.datos.litrosPorDia} L/día`}
            </div>
            {a.resultado === 'Observado' && <Aviso tipo="info">Quedó observado y lo revisa el analista: {a.motivo}</Aviso>}
            {a.estado === 'Rechazado' && (
              <>
                <Aviso>{a.error}</Aviso>
                <button className="boton-texto" onClick={() => descartarDeLaCola(a.id)}>
                  Quitar de la lista
                </button>
              </>
            )}
          </li>
        ))}
      </ul>
      <div className="menu">
        {pendientes > 0 && (
          <button className="boton" onClick={enviar} disabled={enviando || !navigator.onLine}>
            {enviando ? 'Enviando…' : `Enviar ahora (${pendientes})`}
          </button>
        )}
        {pendientes > 0 && !navigator.onLine && <Aviso tipo="info">Sin señal: están seguros en el celular.</Aviso>}
        <Link className="boton boton-secundario" to="/avance">
          Registrar otro avance
        </Link>
      </div>
    </Tarjeta>
  )
}
