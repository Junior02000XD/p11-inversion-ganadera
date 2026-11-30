// Carga datos de demostración usando la API real: un proyecto en cada estado, con sus contratos, compras, guías GMA,
// avances, incidencias, facturas y liquidaciones. Así cada regla del negocio se cumple y los archivos quedan cifrados.
//
// Antes: docker compose up -d --wait, y la API corriendo sobre una base sin estos datos.
// Uso:   node tools/datos-demo/cargar-demo.mjs        (API_URL y MAILPIT_URL cambian las direcciones)
// Después: correr fechas-demo.sql, que reparte los hechos en los últimos meses.
import zlib from 'node:zlib'

process.env.NODE_TLS_REJECT_UNAUTHORIZED = '0' // solo habla con localhost y su certificado de desarrollo
process.removeAllListeners('warning')
const API = process.env.API_URL ?? 'https://localhost:7080'
const MAILPIT = process.env.MAILPIT_URL ?? 'http://localhost:8025'
const CLAVE = 'Prueba.p11-2026'

// ---- Pedidos ----
async function pedir(token, ruta, { metodo, cuerpo, form } = {}) {
  const headers = token ? { Authorization: `Bearer ${token}` } : {}
  if (cuerpo) headers['Content-Type'] = 'application/json'
  const r = await fetch(`${API}/api${ruta}`, { method: metodo ?? (cuerpo || form ? 'POST' : 'GET'), headers, body: form ?? (cuerpo && JSON.stringify(cuerpo)) })
  const texto = await r.text()
  if (!r.ok) throw new Error(`${r.status} ${ruta}: ${texto}`)
  return texto ? JSON.parse(texto) : {}
}

async function codigo(correo) {
  for (let i = 0; i < 40; i++) {
    const { messages } = await (await fetch(`${MAILPIT}/api/v1/search?query=${encodeURIComponent(`to:${correo} subject:código`)}&limit=1`)).json()
    if (messages.length) {
      const otp = messages[0].Subject.match(/\d{6}/)[0]
      await fetch(`${MAILPIT}/api/v1/messages`, { method: 'DELETE', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ IDs: [messages[0].ID] }) })
      return otp
    }
    await new Promise((s) => setTimeout(s, 150))
  }
  throw new Error(`No llegó el código a ${correo}`)
}

// ---- Archivos de evidencia ----
function pdf(...lineas) {
  const texto = lineas.map((l, i) => `BT /F1 ${i ? 12 : 18} Tf 60 ${760 - i * 26} Td (${l.normalize('NFD').replace(/[̀-ͯ()\\]/g, '')}) Tj ET`).join('\n')
  const objetos = ['<< /Type /Catalog /Pages 2 0 R >>', '<< /Type /Pages /Kids [3 0 R] /Count 1 >>',
    '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>',
    `<< /Length ${texto.length} >>\nstream\n${texto}\nendstream`, '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>']
  let salida = '%PDF-1.4\n'
  const posiciones = objetos.map((o, i) => { const p = salida.length; salida += `${i + 1} 0 obj\n${o}\nendobj\n`; return p })
  const xref = salida.length
  salida += `xref\n0 6\n0000000000 65535 f \n${posiciones.map((p) => `${String(p).padStart(10, '0')} 00000 n \n`).join('')}trailer << /Size 6 /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF`
  return new Blob([salida], { type: 'application/pdf' })
}
const CRC = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0 })
const crc = (b) => { let c = 0xffffffff; for (const x of b) c = CRC[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0 }
/** Un potrero dibujado: cielo, pasto y unas manchas. Alcanza como foto de evidencia. */
function foto(semilla = 1) {
  const [w, h] = [320, 200]
  const filas = Buffer.alloc((w * 3 + 1) * h)
  const vacas = Array.from({ length: 9 }, (_, i) => [((i * 97 + semilla * 53) % 290) + 15, 120 + ((i * 41 + semilla * 29) % 65)])
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const cielo = y < 85 + 8 * Math.sin(x / 40 + semilla)
    let c = cielo ? [150 + y / 2, 195 + y / 4, 230] : [95 + ((x * 7 + y * 13) % 22), 135 + ((x * 5 + y * 11) % 26), 62]
    for (const [vx, vy] of vacas) if (((x - vx) / 11) ** 2 + ((y - vy) / 6) ** 2 < 1) c = (x + vx) % 9 < 4 ? [245, 240, 230] : [90, 58, 36]
    const p = y * (w * 3 + 1) + 1 + x * 3
    filas[p] = c[0]; filas[p + 1] = c[1]; filas[p + 2] = c[2]
  }
  const trozo = (tipo, datos) => {
    const t = Buffer.concat([Buffer.from(tipo), datos]); const largo = Buffer.alloc(4); largo.writeUInt32BE(datos.length); const suma = Buffer.alloc(4); suma.writeUInt32BE(crc(t))
    return Buffer.concat([largo, t, suma])
  }
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 2
  return new Blob([Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), trozo('IHDR', ihdr), trozo('IDAT', zlib.deflateSync(filas)), trozo('IEND', Buffer.alloc(0))])], { type: 'image/png' })
}
function form(datos, archivo, blob, nombre) {
  const f = new FormData()
  for (const [k, v] of Object.entries(datos)) f.append(k, String(v))
  if (archivo) f.append(archivo, blob, nombre)
  return f
}
const dia = (n) => new Date(Date.now() - 4 * 3600e3 + n * 864e5).toISOString().slice(0, 10)
const momento = (n) => new Date(Date.now() + n * 864e5 - 3600e3).toISOString()

// ---- Cuentas ----
let ci = 6100000
async function entrar(correo, contrasena = CLAVE) {
  return (await pedir(null, '/auth/login', { cuerpo: { correo, contrasena } })).token
}
async function cuenta(nombre, correo, rol) {
  await pedir(null, '/auth/registro', { cuerpo: { nombre, correo, celular: '70012345', ci: String(ci++), contrasena: CLAVE, rol } })
  await pedir(null, '/auth/otp/verificar', { cuerpo: { correo, codigo: await codigo(correo) } })
  const token = await entrar(correo)
  const f = form({ consentimiento: 'true' })
  for (const [i, c] of ['ciFrente', 'ciDorso', 'selfie'].entries()) f.append(c, foto(i + 1), `${c}.png`)
  await pedir(token, '/verificacion', { form: f })
  return { correo, token, nombre }
}

const analista = { correo: 'analista@p11.local', token: await entrar('analista@p11.local', 'Analista.p11-2026') }
const marta = await cuenta('Marta Rojas Peña', 'marta.rojas@p11.local', 'Productor')
const jorge = await cuenta('Jorge Vaca Suárez', 'jorge.vaca@p11.local', 'Productor')
const carla = await cuenta('Carla Méndez Ortiz', 'carla.mendez@p11.local', 'Inversionista')
const diego = await cuenta('Diego Flores Rocha', 'diego.flores@p11.local', 'Inversionista')
const lucia = await cuenta('Lucía Camacho Vega', 'lucia.camacho@p11.local', 'Inversionista')
for (const p of [marta, jorge])
  for (const tipo of ['Runsa', 'TituloPropiedad']) {
    const d = await pedir(p.token, '/productor/documentos', { form: form({ tipo }, 'archivo', pdf(tipo === 'Runsa' ? 'Registro RUNSA' : 'Titulo de propiedad', `Titular: ${p.nombre}`), `${tipo}.pdf`) })
    await pedir(analista.token, `/analista/documentos/${d.id}/decision`, { cuerpo: { aprobar: true } })
  }

// ---- Pasos del ciclo ----
const visita = { fechaVisita: dia(-1), predioCoincide: true, aguaSuficiente: true, pasturaSuficiente: true, infraestructuraAdecuada: true, sanidadVigente: true }
const comunes = { engorde: { linea: 'Engorde', pesoInicialKg: 200, pesoMetaKg: 420, participacionProductorPct: 30, inversionMinimaBs: 700, plazoMeses: 10 }, lecheria: { linea: 'Lecheria', precioLitroBs: 4.2, participacionProductorPct: 35, inversionMinimaBs: 700, plazoMeses: 12 } }
const ficha = async (p, tipo, datos) => (await pedir(p.token, '/proyectos', { cuerpo: { ...comunes[tipo], ...datos } })).id
const enviar = (p, id) => pedir(p.token, `/proyectos/${id}/enviar-revision`, { metodo: 'POST' })
const publicar = (id, nivelRiesgo, riesgos, s) => pedir(analista.token, `/analista/proyectos/${id}/decision`, { cuerpo: { decision: 'Aprobar', observaciones: 'Visita conforme.', nivelRiesgo, riesgos, ...s, ...visita } })
const supuestos = { rendimientoPct: 55, costosPct: 33, mortalidadPct: 2, variacionPct: 12 }
async function publicado(p, tipo, datos, riesgo = 'Medio', riesgos = 'Mortalidad, sequía o caída del precio del kilo vivo.', s = supuestos) {
  const id = await ficha(p, tipo, datos)
  await enviar(p, id)
  await publicar(id, riesgo, riesgos, s)
  return id
}
async function invertir(inv, proyectoId, montoBs) {
  const { id } = await pedir(inv.token, '/inversiones', { cuerpo: { proyectoId, montoBs } })
  await pedir(inv.token, `/inversiones/${id}/contrato/codigo`, { cuerpo: { aceptaRiesgos: true } })
  await pedir(inv.token, `/inversiones/${id}/contrato/firmar`, { cuerpo: { aceptaRiesgos: true, codigo: await codigo(inv.correo) } })
  await pedir(inv.token, `/inversiones/${id}/pago`, { metodo: 'POST' })
  await pedir(inv.token, `/inversiones/${id}/pago/confirmar`, { cuerpo: { aprobado: true } })
  return id
}
const comprar = async (id, fecha, proveedor, cabezas, kg, costo, caravanas) =>
  (await pedir(analista.token, `/compras/${id}/lotes`, { form: form({ fechaCompra: dia(fecha), proveedor, cantidadCabezas: cabezas, pesoPromedioKg: kg, costoTotalBs: costo, caravanas }, 'factura', pdf('Factura de compra', `${cabezas} cabezas`, `Bs ${costo}`, proveedor), 'factura-compra.pdf') })).id
const trasladar = (lote, fecha, guia, origen, destino, cabezas, llegaron = cabezas) =>
  pedir(analista.token, `/compras/lotes/${lote}/traslados`, { form: form({ numeroGuia: guia, fechaEmisionGuia: dia(fecha - 1), fechaVencimientoGuia: dia(fecha + 2), origen, destino, fechaSalida: dia(fecha), fechaLlegada: dia(fecha), cabezasEnviadas: cabezas, cabezasRecibidas: llegaron }, 'guia', pdf('Guia de Movimiento Animal', guia, `${origen} - ${destino}`), `${guia}.pdf`) })
const iniciar = (id) => pedir(analista.token, `/compras/${id}/iniciar`, { metodo: 'POST' })
const avance = (p, id, cuando, cabezasVivas, medida, gps, semilla) =>
  pedir(p.token, `/avances/${id}`, { form: form({ id: crypto.randomUUID(), fechaMedicion: momento(cuando), cabezasVivas, latitud: gps[0], longitud: gps[1], ...medida }, 'foto', foto(semilla), 'control.png') })
const gastar = (p, id, fecha, categoria, descripcion, monto) =>
  pedir(p.token, `/cuentas/${id}/gastos`, { form: form({ categoria, fecha: dia(fecha), descripcion, montoBs: monto }, 'comprobante', pdf('Comprobante', descripcion, `Bs ${monto}`), 'comprobante.pdf') })
const vender = (p, id, fecha, tipo, comprador, cantidad, monto, factura) =>
  pedir(p.token, `/cuentas/${id}/ventas`, { form: form({ tipo, fecha: dia(fecha), comprador, cantidad, montoBs: monto, numeroFactura: factura }, 'factura', pdf('Factura de venta', factura, comprador, `Bs ${monto}`), `${factura}.pdf`) })
const cerrarCiclo = (p, id) => pedir(p.token, `/cuentas/${id}/cerrar-ciclo`, { metodo: 'POST' })
const reportar = async (p, id, fecha, tipo, cabezas, descripcion, gasto) =>
  (await pedir(p.token, `/incidencias/${id}`, { form: form({ tipo, fechaOcurrencia: dia(fecha), cabezasAfectadas: cabezas, descripcion, gastoExtraordinarioBs: gasto }, 'evidencia', foto(7), 'evidencia.png') })).id
async function validarIncidencia(p, id) {
  await pedir(p.token, `/incidencias/${id}/certificado`, { form: form({}, 'archivo', pdf('Certificado veterinario', 'Causa confirmada en la visita'), 'certificado.pdf') })
  await pedir(analista.token, `/incidencias/${id}/resolucion`, { cuerpo: { aceptar: true, texto: 'Certificado conforme con la evidencia.' } })
}
async function liquidar(id) {
  await pedir(analista.token, `/liquidaciones/${id}/calcular`, { metodo: 'POST' })
  await pedir(analista.token, `/liquidaciones/${id}/aprobar/codigo`, { metodo: 'POST' })
  await pedir(analista.token, `/liquidaciones/${id}/aprobar`, { cuerpo: { codigo: await codigo(analista.correo) } })
}
async function cobrar(inv, proyectoId, cuenta) {
  const l = (await pedir(inv.token, '/liquidaciones/mias')).find((x) => x.proyectoId === proyectoId)
  const pago = l.pagos[0].id
  await pedir(inv.token, `/liquidaciones/pagos/${pago}/codigo`, { metodo: 'POST' })
  await pedir(inv.token, `/liquidaciones/pagos/${pago}/conformidad`, { cuerpo: { codigo: await codigo(inv.correo), banco: 'Banco Unión', numeroCuenta: cuenta } })
}
const listo = (texto) => console.log('✓', texto)

// ---- 1. Liquidado: el ejemplo de la guía (Bs 240.000 recaudados, utilidad neta Bs 45.600) ----
const pailon = await publicado(marta, 'engorde', { nombre: 'Engorde Pailón Norte', ubicacion: 'Pailón, Santa Cruz', montoRequeridoBs: 240000, financiamientoMinimoBs: 170000, cantidadAnimales: 40, costosEstimadosBs: 78000 }, 'Bajo')
await invertir(carla, pailon, 137600); await invertir(lucia, pailon, 100000); await invertir(diego, pailon, 2400)
await trasladar(await comprar(pailon, -290, 'Hacienda San Antonio', 40, 200, 162000, 'SA-101 a SA-140'), -288, 'GMA-004411', 'San Ignacio de Velasco', 'Pailón', 40)
await iniciar(pailon)
const gpsPailon = [-17.6592, -62.7197]
await avance(marta, pailon, -285, 40, { pesoPromedioKg: 201 }, gpsPailon, 1)
await gastar(marta, pailon, -270, 'Sanidad', 'Vacunas y desparasitación', 9000)
await gastar(marta, pailon, -240, 'Alimentacion', 'Silo de sorgo y sales, primer semestre', 34000)
await avance(marta, pailon, -200, 40, { pesoPromedioKg: 265 }, gpsPailon, 2)
const muerte = await reportar(marta, pailon, -180, 'Mortalidad', 1, 'Un novillo murió por timpanismo', 2000)
await validarIncidencia(marta, muerte)
await avance(marta, pailon, -120, 39, { pesoPromedioKg: 330 }, gpsPailon, 3)
await gastar(marta, pailon, -100, 'ManoDeObra', 'Vaqueros y encargado', 20000)
await vender(marta, pailon, -40, 'Ganado', 'Frigorífico Oriental', 20, 148000, 'F-2101')
await gastar(marta, pailon, -35, 'Transporte', 'Flete al frigorífico', 15000)
await avance(marta, pailon, -30, 19, { pesoPromedioKg: 408 }, gpsPailon, 4)
await vender(marta, pailon, -20, 'Ganado', 'Frigorífico Oriental', 19, 142000, 'F-2118')
await cerrarCiclo(marta, pailon); await liquidar(pailon)
await cobrar(carla, pailon, '4010557788'); await cobrar(lucia, pailon, '1000234567'); await cobrar(diego, pailon, '4010998877')
listo('Engorde Pailón Norte: liquidado')

// ---- 2. En liquidación: aprobada, Lucía conforme, falta Diego (para cobrar en vivo) ----
const tambo = await publicado(jorge, 'lecheria', { nombre: 'Tambo San Julián', ubicacion: 'San Julián, Santa Cruz', montoRequeridoBs: 180000, financiamientoMinimoBs: 120000, vacasEnOrdeno: 20, litrosPorDia: 240 }, 'Medio', 'Mastitis, baja de producción o caída del precio del litro.', { rendimientoPct: 48, costosPct: 28, mortalidadPct: 1, variacionPct: 10 })
await invertir(lucia, tambo, 150000); await invertir(diego, tambo, 30000)
await trasladar(await comprar(tambo, -330, 'Cabaña El Carmen', 20, 420, 130000, 'EC-01 a EC-20'), -329, 'GMA-004502', 'Warnes', 'San Julián', 20)
await iniciar(tambo)
await gastar(jorge, tambo, -300, 'Alimentacion', 'Balanceado y pastura', 42000)
for (const [n, l] of [[-320, 236], [-230, 252], [-140, 247], [-50, 241]]) await avance(jorge, tambo, n, 20, { litrosPorDia: l }, [-16.9052, -62.6183], Math.abs(n))
const leche = (fecha, n) => vender(jorge, tambo, fecha, 'Leche', 'Planta PIL Santa Cruz', 21500, 90300, `L-30${n}`)
await leche(-270, 1)
await gastar(jorge, tambo, -200, 'Alimentacion', 'Balanceado, segundo trimestre', 70000)
await leche(-180, 2)
await gastar(jorge, tambo, -120, 'ManoDeObra', 'Ordeñadores, primer semestre', 75000)
await leche(-90, 3)
await gastar(jorge, tambo, -80, 'Sanidad', 'Veterinario y control de mastitis', 14000)
await gastar(jorge, tambo, -60, 'Alimentacion', 'Balanceado, último trimestre', 72000)
await leche(-25, 4)
await gastar(jorge, tambo, -20, 'ManoDeObra', 'Ordeñadores, segundo semestre', 70000)
await vender(jorge, tambo, -10, 'Ganado', 'Remate Fexpocruz', 20, 128000, 'R-0917')
await cerrarCiclo(jorge, tambo); await liquidar(tambo); await cobrar(lucia, tambo, '1000234567')
listo('Tambo San Julián: en liquidación')

// ---- 3. Vendido: el analista puede calcular en vivo ----
const yapacani = await publicado(marta, 'engorde', { nombre: 'Engorde Yapacaní', ubicacion: 'Yapacaní, Santa Cruz', montoRequeridoBs: 120000, financiamientoMinimoBs: 90000, cantidadAnimales: 20, costosEstimadosBs: 38000 })
await invertir(carla, yapacani, 80000); await invertir(diego, yapacani, 40000)
await trasladar(await comprar(yapacani, -260, 'Estancia La Esperanza', 20, 205, 81000, 'LE-01 a LE-20'), -259, 'GMA-004733', 'San Carlos', 'Yapacaní', 20)
await iniciar(yapacani)
await avance(marta, yapacani, -250, 20, { pesoPromedioKg: 206 }, [-17.4031, -63.8847], 5)
await gastar(marta, yapacani, -200, 'Alimentacion', 'Pastura y sales', 26000)
await avance(marta, yapacani, -90, 20, { pesoPromedioKg: 340 }, [-17.4031, -63.8847], 6)
await gastar(marta, yapacani, -60, 'Sanidad', 'Vacunas', 5000)
await vender(marta, yapacani, -6, 'Ganado', 'Frigorífico Oriental', 20, 139000, 'F-2203')
await cerrarCiclo(marta, yapacani)
listo('Engorde Yapacaní: vendido')

// ---- 4. En ejecución: con un avance observado y una incidencia abierta ----
const chiquitania = await publicado(marta, 'engorde', { nombre: 'Engorde Chiquitania', ubicacion: 'San Ignacio de Velasco, Santa Cruz', montoRequeridoBs: 180000, financiamientoMinimoBs: 130000, cantidadAnimales: 30, costosEstimadosBs: 58000 })
await invertir(carla, chiquitania, 110000); await invertir(diego, chiquitania, 70000)
await trasladar(await comprar(chiquitania, -95, 'Hacienda San Antonio', 30, 200, 121000, 'SA-201 a SA-230'), -94, 'GMA-005120', 'Concepción', 'San Ignacio de Velasco', 30)
await iniciar(chiquitania)
const gpsChiq = [-16.3734, -60.9608]
await avance(marta, chiquitania, -90, 30, { pesoPromedioKg: 202 }, gpsChiq, 8)
await gastar(marta, chiquitania, -70, 'Alimentacion', 'Silo de maíz', 14000)
await avance(marta, chiquitania, -60, 30, { pesoPromedioKg: 228 }, gpsChiq, 9)
await gastar(marta, chiquitania, -45, 'Sanidad', 'Desparasitación', 3200)
await avance(marta, chiquitania, -30, 30, { pesoPromedioKg: 256 }, gpsChiq, 10)
await avance(marta, chiquitania, -4, 30, { pesoPromedioKg: 331 }, gpsChiq, 11) // error de balanza: queda observado
await reportar(marta, chiquitania, -2, 'Enfermedad', 2, 'Dos novillos con cojera; se aislaron en el corral', 650)
listo('Engorde Chiquitania: en ejecución')

// ---- 5. En compra y traslado: falta la guía (para registrar en vivo) ----
const beni = await publicado(jorge, 'engorde', { nombre: 'Recría Cuatro Cañadas', ubicacion: 'Cuatro Cañadas, Santa Cruz', montoRequeridoBs: 90000, financiamientoMinimoBs: 60000, cantidadAnimales: 15, costosEstimadosBs: 28000 })
await invertir(lucia, beni, 90000)
await comprar(beni, -3, 'Estancia El Trébol', 15, 198, 59400, 'ET-01 a ET-15')
listo('Recría Cuatro Cañadas: en compra y traslado')

// ---- 6. En financiamiento: abierto para invertir en vivo, y otro de riesgo alto ----
const okinawa = await publicado(jorge, 'engorde', { nombre: 'Engorde Okinawa', ubicacion: 'Okinawa Uno, Santa Cruz', montoRequeridoBs: 240000, financiamientoMinimoBs: 160000, cantidadAnimales: 40, costosEstimadosBs: 76000 }, 'Bajo')
await invertir(carla, okinawa, 95000); await invertir(lucia, okinawa, 60000)
const santaRosa = await publicado(jorge, 'lecheria', { nombre: 'Tambo Santa Rosa', ubicacion: 'Santa Rosa del Sara, Santa Cruz', montoRequeridoBs: 150000, financiamientoMinimoBs: 100000, vacasEnOrdeno: 18, litrosPorDia: 216, inversionMinimaBs: 2000 }, 'Alto', 'Predio alquilado, poca experiencia en lechería y precio del litro variable.', { rendimientoPct: 44, costosPct: 30, mortalidadPct: 2, variacionPct: 15 })
await invertir(carla, santaRosa, 12000)
listo('Engorde Okinawa y Tambo Santa Rosa: en financiamiento')

// ---- 7. Cerrado sin fondos (fechas-demo.sql pone su fecha en el pasado y la API la cierra sola) ----
const ascension = await publicado(jorge, 'engorde', { nombre: 'Engorde Ascensión', ubicacion: 'Ascensión de Guarayos, Santa Cruz', montoRequeridoBs: 300000, financiamientoMinimoBs: 210000, cantidadAnimales: 50, costosEstimadosBs: 95000 }, 'Alto')
await invertir(carla, ascension, 25000); await invertir(diego, ascension, 15000)
listo('Engorde Ascensión: cerrará sin fondos')

// ---- 8. Antes de publicar: en revisión, observado y rechazado ----
await enviar(marta, await ficha(marta, 'lecheria', { nombre: 'Lechería Cotoca', ubicacion: 'Cotoca, Santa Cruz', montoRequeridoBs: 160000, financiamientoMinimoBs: 110000, vacasEnOrdeno: 19, litrosPorDia: 228 }))
for (const [nombre, ubicacion, decision, observaciones] of [
  ['Engorde Montero', 'Montero, Santa Cruz', 'Observar', 'Detalla el plan de alimentación para la época seca.'],
  ['Cría Roboré', 'Roboré, Santa Cruz', 'Rechazar', 'El predio no tiene agua todo el año.'],
]) {
  const id = await ficha(jorge, 'engorde', { nombre, ubicacion, montoRequeridoBs: 120000, financiamientoMinimoBs: 80000, cantidadAnimales: 20, costosEstimadosBs: 39000 })
  await enviar(jorge, id)
  await pedir(analista.token, `/analista/proyectos/${id}/decision`, { cuerpo: { decision, observaciones, ...visita, aguaSuficiente: decision !== 'Rechazar', pasturaSuficiente: false } })
}
listo('Lechería Cotoca en revisión, Engorde Montero observado y Cría Roboré rechazado')
console.log(`\nCuentas (clave ${CLAVE}): ${[marta, jorge, carla, diego, lucia].map((c) => c.correo).join(', ')}`)
