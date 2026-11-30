import { Link } from 'react-router'
import { formatoDia, textoEstadoIncidencia } from '../../api'
import { Cargando, Tarjeta, Vacio, useDatos } from '../../componentes'
import { ANALISTA } from '../../roles'
import { useSesion } from '../../sesion'

/** CU «Gestionar incidencias» (RF-20): el productor reporta y el analista valida. */
export default function Incidencias() {
  const { usuario } = useSesion()
  const { datos, error } = useDatos('/incidencias')
  if (!datos) return <Cargando titulo="Incidencias" error={error} />
  return (
    <Tarjeta titulo="Incidencias" subtitulo="Mortalidad, enfermedad, robo o clima, con su evidencia." ancha>
      {usuario.rol !== ANALISTA && (
        <Link className="boton" to="/incidencias/nueva">
          Reportar incidencia
        </Link>
      )}
      {datos.length === 0 && <Vacio>No hay incidencias reportadas.</Vacio>}
      <ul className="lista">
        {datos.map((i) => (
          <li key={i.id} className="item">
            <div className="item-cabecera">
              <strong>
                {i.tipo} · {i.cabezasAfectadas} cabezas
              </strong>
              <span className={`chip chip-${i.estado}`}>{textoEstadoIncidencia[i.estado]}</span>
            </div>
            <div className="tenue">
              {i.proyecto} · {formatoDia(i.fechaOcurrencia)} · {i.descripcion}
            </div>
            <Link to={`/incidencias/${i.id}`}>Ver seguimiento</Link>
          </li>
        ))}
      </ul>
    </Tarjeta>
  )
}
