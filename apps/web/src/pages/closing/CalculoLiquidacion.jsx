import { formatoBs, formatoPct } from '../../api'

/** RF-23: la cuenta paso a paso, igual para el analista y el inversionista. `c` es el cálculo que arma la API. */
export default function CalculoLiquidacion({ c, capitalBs }) {
  const fila = (texto, monto, clase = '') => (
    <div className={clase} key={texto}>
      <dt>{texto}</dt>
      <dd>{formatoBs(monto)}</dd>
    </div>
  )
  return (
    <dl className="datos calculo">
      {c.detalle.map((l, i) => (
        <div key={i} className={`nivel-${Math.min(l.nivel, 2)}`}>
          <dt>
            {l.nivel === 0 && i > 0 ? '− ' : ''}
            {l.nombre}
          </dt>
          <dd>{formatoBs(l.totalBs)}</dd>
        </div>
      ))}
      {fila('Utilidad bruta', c.utilidadBrutaBs, 'datos-total')}
      {fila(`− Comisión de la plataforma (${formatoPct(c.comisionPct)} de la ganancia)`, c.comisionBs)}
      {fila('Utilidad neta', c.utilidadNetaBs, 'datos-total')}
      {fila(`Productor (${formatoPct(c.participacionProductorPct)})`, c.parteProductorBs)}
      {fila('Inversionistas', c.parteInversionistasBs)}
      {capitalBs != null && fila('+ Capital que se devuelve', capitalBs)}
      {capitalBs != null && fila('Total para los inversionistas', capitalBs + c.parteInversionistasBs, 'datos-total')}
    </dl>
  )
}
