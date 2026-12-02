import { useState } from 'react'
import { Link } from 'react-router'
import { Tarjeta } from '../../componentes'
import { buscarProyecto, incidencias } from '../../datosEjemplo'
import { PRODUCTOR } from '../../roles'
import { useSesion } from '../../sesion'

/** CU «Gestionar incidencias» (RF-20): el productor reporta y el analista hace el seguimiento. */
export default function Incidencias() {
  const { usuario } = useSesion()
  const [locales] = useState(() => JSON.parse(localStorage.getItem('p11.incidencias') ?? '[]'))
  const elementos = [...locales, ...incidencias]
  return (
    <Tarjeta titulo="Incidencias" subtitulo="Mortalidad, enfermedad, robo o clima, con su evidencia." ancha>
      {usuario?.rol === PRODUCTOR && (
        <Link className="boton" to="/incidencias/nueva">
          Reportar incidencia
        </Link>
      )}
      <ul className="lista">
        {elementos.map((i) => (
          <li key={i.id} className="item">
            <div className="item-cabecera">
              <strong>
                #{i.id} · {i.tipo}
              </strong>
              <span className={`chip ${i.estado === 'Cerrada' ? 'chip-Aprobado' : ''}`}>{i.estado}</span>
            </div>
            <div className="tenue">
              {i.proyectoId ? `${buscarProyecto(i.proyectoId).nombre} · ` : 'Engorde Chiquitania 2026 · '}{i.detalle} · {i.fecha ? new Date(i.fecha).toLocaleDateString('es-BO') : i.fecha}
            </div>
            {i.ubicacion && <div className="tenue">GPS: {i.ubicacion.latitud.toFixed(5)}, {i.ubicacion.longitud.toFixed(5)}</div>}
            {i.fotoNombre && <div className="tenue">Evidencia capturada: {i.fotoNombre}</div>}
            {i.fotoData && <img src={i.fotoData} alt={`Evidencia de ${i.tipo}`} style={{ maxWidth: 'min(100%, 320px)', borderRadius: 8 }} />}
            <Link to={`/incidencias/${i.id}`}>Ver seguimiento</Link>
          </li>
        ))}
      </ul>
    </Tarjeta>
  )
}
