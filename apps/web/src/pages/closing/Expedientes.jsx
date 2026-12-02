import { Link } from 'react-router'
import { textoEstadoProyecto, textoLinea } from '../../api'
import { Cargando, Tarjeta, Vacio, useDatos } from '../../componentes'

/** CU «Consultar expediente del proyecto» (RF-22): elegir el proyecto cuyo expediente se abre. */
export default function Expedientes() {
  const { datos, error } = useDatos('/expedientes')
  if (!datos) return <Cargando titulo="Expedientes" error={error} />
  return (
    <Tarjeta titulo="Expedientes" subtitulo="Todo lo que pasó en cada proyecto, en orden y con sus documentos." ancha>
      {datos.length === 0 && <Vacio>Todavía no hay expedientes para ver. Se abren cuando un proyecto se publica.</Vacio>}
      <ul className="lista">
        {datos.map((p) => (
          <li key={p.id} className="item">
            <div className="item-cabecera">
              <strong>{p.nombre}</strong>
              <span className={`chip chip-${p.estado}`}>{textoEstadoProyecto[p.estado]}</span>
            </div>
            <div className="tenue">
              {textoLinea(p.linea)} · {p.ubicacion}
            </div>
            <Link to={`/expedientes/${p.id}`}>Abrir expediente</Link>
          </li>
        ))}
      </ul>
    </Tarjeta>
  )
}
