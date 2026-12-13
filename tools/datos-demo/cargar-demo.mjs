// Carga datos de demostración usando la API real: varios proyectos en cada estado, con sus contratos, compras, guías GMA,
// avances, incidencias, facturas y liquidaciones. Así cada regla del negocio se cumple y los archivos quedan cifrados.
// Cada etapa que se usa en vivo tiene al menos tres proyectos: uno para ensayar, otro para la presentación y uno de repuesto.
//
// Antes: docker compose up -d --wait, y la API corriendo sobre una base sin estos datos.
// Uso:   node tools/datos-demo/cargar-demo.mjs                 (API_URL y MAILPIT_URL cambian las direcciones)
//        node tools/datos-demo/cargar-demo.mjs --solo-archivos (solo escribe los archivos para subir en vivo)
// Después: correr fechas-demo.sql, que reparte los hechos en los últimos meses.
import zlib from 'node:zlib'
import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

process.env.NODE_TLS_REJECT_UNAUTHORIZED = '0' // solo habla con localhost y su certificado de desarrollo
process.removeAllListeners('warning')
const API = process.env.API_URL ?? 'http://localhost:5080'
const MAILPIT = process.env.MAILPIT_URL ?? 'http://localhost:8025'
// Clave fácil para la demo, que igual cumple la regla de la API (8 caracteres, mayúscula, minúscula, número y símbolo).
// feria.sh se la pone también a las cuentas de la semilla (admin, analista y los usuarios de prueba).
const CLAVE = process.env.CLAVE_DEMO ?? 'Vaca.1234'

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
function pdfBytes(...lineas) {
  const texto = lineas.map((l, i) => `BT /F1 ${i ? 12 : 18} Tf 60 ${760 - i * 26} Td (${l.normalize('NFD').replace(/[̀-ͯ()\\]/g, '')}) Tj ET`).join('\n')
  const objetos = ['<< /Type /Catalog /Pages 2 0 R >>', '<< /Type /Pages /Kids [3 0 R] /Count 1 >>',
    '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>',
    `<< /Length ${texto.length} >>\nstream\n${texto}\nendstream`, '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>']
  let salida = '%PDF-1.4\n'
  const posiciones = objetos.map((o, i) => { const p = salida.length; salida += `${i + 1} 0 obj\n${o}\nendobj\n`; return p })
  const xref = salida.length
  salida += `xref\n0 6\n0000000000 65535 f \n${posiciones.map((p) => `${String(p).padStart(10, '0')} 00000 n \n`).join('')}trailer << /Size 6 /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF`
  return Buffer.from(salida, 'latin1')
}
const pdf = (...lineas) => new Blob([pdfBytes(...lineas)], { type: 'application/pdf' })
const CRC = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0 })
const crc = (b) => { let c = 0xffffffff; for (const x of b) c = CRC[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0 }
/** Un potrero dibujado: cielo, pasto y unas manchas. Alcanza como foto de evidencia. */
function fotoBytes(semilla = 1) {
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
  return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), trozo('IHDR', ihdr), trozo('IDAT', zlib.deflateSync(filas)), trozo('IEND', Buffer.alloc(0))])
}
const foto = (semilla) => new Blob([fotoBytes(semilla)], { type: 'image/png' })
function form(datos, archivo, blob, nombre) {
  const f = new FormData()
  for (const [k, v] of Object.entries(datos)) f.append(k, String(v))
  if (archivo) f.append(archivo, blob, nombre)
  return f
}
const dia = (n) => new Date(Date.now() - 4 * 3600e3 + n * 864e5).toISOString().slice(0, 10)
const momento = (n) => new Date(Date.now() + n * 864e5 - 3600e3).toISOString()

// ---- Archivos para subir a mano durante la presentación ----
function escribirArchivos() {
  const carpeta = path.join(path.dirname(fileURLToPath(import.meta.url)), 'archivos')
  fs.mkdirSync(carpeta, { recursive: true })
  const archivos = {
    '01-ci-frente.png': fotoBytes(1), '02-ci-dorso.png': fotoBytes(2), '03-selfie.png': fotoBytes(3),
    '04-selfie-revision.png': fotoBytes(4), // el nombre con «revision» manda la verificación a revisión manual
    '05-runsa.pdf': pdfBytes('Registro RUNSA', 'Predio ganadero inscrito'), '06-titulo-propiedad.pdf': pdfBytes('Titulo de propiedad', 'Predio rural'),
    '07-factura-compra.pdf': pdfBytes('Factura de compra', '20 cabezas', 'Bs 81000', 'Estancia La Esperanza'),
    '08-guia-gma.pdf': pdfBytes('Guia de Movimiento Animal', 'GMA-009001', 'Origen - destino'),
    '09-foto-avance.png': fotoBytes(12), '10-evidencia-incidencia.png': fotoBytes(7),
    '11-certificado-veterinario.pdf': pdfBytes('Certificado veterinario', 'Causa confirmada en la visita'),
    '12-comprobante-gasto.pdf': pdfBytes('Comprobante', 'Sales minerales', 'Bs 2500'),
    '13-factura-venta.pdf': pdfBytes('Factura de venta', 'F-9001', 'Frigorifico Oriental'),
  }
  for (const [nombre, datos] of Object.entries(archivos)) fs.writeFileSync(path.join(carpeta, nombre), datos)
  console.log(`✓ ${Object.keys(archivos).length} archivos para subir en vivo, en ${carpeta}`)
}
escribirArchivos()
if (process.argv.includes('--solo-archivos')) process.exit(0)

// ---- Cuentas ----
let ci = 6100000
async function entrar(correo, contrasena = CLAVE) {
  return (await pedir(null, '/auth/login', { cuerpo: { correo, contrasena } })).token
}
/** Registro con el código del correo, sin verificar la identidad. */
async function registrar(nombre, correo, rol) {
  await pedir(null, '/auth/registro', { cuerpo: { nombre, correo, celular: '70012345', ci: String(ci++), contrasena: CLAVE, rol } })
  await pedir(null, '/auth/otp/verificar', { cuerpo: { correo, codigo: await codigo(correo) } })
  return { correo, token: await entrar(correo), nombre }
}
/** Registro y verificación de identidad. Con una selfie «revision», queda esperando al analista (RF-04). */
async function cuenta(nombre, correo, rol, selfie = 'selfie.png') {
  const c = await registrar(nombre, correo, rol)
  const f = form({ consentimiento: 'true' })
  for (const [i, campo] of ['ciFrente', 'ciDorso', 'selfie'].entries()) f.append(campo, foto(i + 1), campo === 'selfie' ? selfie : `${campo}.png`)
  await pedir(c.token, '/verificacion', { form: f })
  return c
}
/** RUNSA y título del predio (RF-05). Sin aprobar, el productor todavía no puede postular. */
async function documentosPredio(p, aprobar = true) {
  for (const tipo of ['Runsa', 'TituloPropiedad']) {
    const d = await pedir(p.token, '/productor/documentos', { form: form({ tipo }, 'archivo', pdf(tipo === 'Runsa' ? 'Registro RUNSA' : 'Titulo de propiedad', `Titular: ${p.nombre}`), `${tipo}.pdf`) })
    if (aprobar) await pedir(analista.token, `/analista/documentos/${d.id}/decision`, { cuerpo: { aprobar: true } })
  }
}

const analista = { correo: 'analista@p11.local', token: await entrar('analista@p11.local') }
const marta = await cuenta('Marta Rojas Peña', 'marta.rojas@p11.local', 'Productor')
const jorge = await cuenta('Jorge Vaca Suárez', 'jorge.vaca@p11.local', 'Productor')
const carla = await cuenta('Carla Méndez Ortiz', 'carla.mendez@p11.local', 'Inversionista')
const diego = await cuenta('Diego Flores Rocha', 'diego.flores@p11.local', 'Inversionista')
const lucia = await cuenta('Lucía Camacho Vega', 'lucia.camacho@p11.local', 'Inversionista')
for (const p of [marta, jorge]) await documentosPredio(p)
const rosa = await cuenta('Rosa Antelo Justiniano', 'rosa.antelo@p11.local', 'Productor')
const pedro = await cuenta('Pedro Justiniano Melgar', 'pedro.justiniano@p11.local', 'Productor')
for (const p of [rosa, pedro]) await documentosPredio(p)
const andres = await cuenta('Andrés Salvatierra Paz', 'andres.salvatierra@p11.local', 'Inversionista')
const valeria = await cuenta('Valeria Paz Arteaga', 'valeria.paz@p11.local', 'Inversionista')
const fernando = await cuenta('Fernando Ribera Añez', 'fernando.ribera@p11.local', 'Inversionista')
listo('Cuentas verificadas: 4 productores y 6 inversionistas')

// ---- Pasos del ciclo ----
const visita = { fechaVisita: dia(-1), predioCoincide: true, aguaSuficiente: true, pasturaSuficiente: true, infraestructuraAdecuada: true, sanidadVigente: true }
const comunes = { engorde: { linea: 'Engorde', pesoInicialKg: 200, pesoMetaKg: 420, participacionProductorPct: 30, inversionMinimaBs: 700, plazoMeses: 10 }, lecheria: { linea: 'Lecheria', precioLitroBs: 4.2, participacionProductorPct: 35, inversionMinimaBs: 700, plazoMeses: 12 } }
const ficha = async (p, tipo, datos) => (await pedir(p.token, '/proyectos', { cuerpo: { ...comunes[tipo], ...datos } })).id
const enviar = (p, id) => pedir(p.token, `/proyectos/${id}/enviar-revision`, { metodo: 'POST' })
const publicar = (id, nivelRiesgo, riesgos, s) => pedir(analista.token, `/analista/proyectos/${id}/decision`, { cuerpo: { decision: 'Aprobar', observaciones: 'Visita conforme.', nivelRiesgo, riesgos, ...s, ...visita } })
const supuestos = { rendimientoPct: 55, costosPct: 33, mortalidadPct: 2, variacionPct: 12 }
const supuestosLeche = { rendimientoPct: 48, costosPct: 28, mortalidadPct: 1, variacionPct: 10 }
const riesgosLeche = 'Mastitis, baja de producción o caída del precio del litro.'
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
const aportar = async (id, aportes) => { for (const [inv, monto] of aportes) await invertir(inv, id, monto) }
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
const reclamarSeguro = (id, numeroPoliza, monto) =>
  pedir(analista.token, `/incidencias/${id}/reclamo`, { cuerpo: { aseguradora: 'Seguros Illimani', numeroPoliza, montoReclamadoBs: monto } })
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
function listo(texto) { console.log('✓', texto) }
/** Guías y facturas no se repiten entre copias: la copia k antepone k al número (GMA-004411 → GMA-1004411). */
const sello = (texto, k) => (k ? texto.replace(/(\d+)$/, (d) => `${k}${d}`) : texto)

// ---- Escenarios. Cada uno se llama varias veces; la primera llamada es la de siempre (la de la guía de estudio). ----

/** Liquidado: Bs 240.000 recaudados, utilidad neta Bs 45.600 y saldo 0. */
async function liquidado(k, p, nombre, ubicacion, origen, gps, aportes, cuentasBanco) {
  const id = await publicado(p, 'engorde', { nombre, ubicacion, montoRequeridoBs: 240000, financiamientoMinimoBs: 170000, cantidadAnimales: 40, costosEstimadosBs: 78000 }, 'Bajo')
  await aportar(id, aportes)
  await trasladar(await comprar(id, -290, 'Hacienda San Antonio', 40, 200, 162000, sello('SA-101 a SA-140', k)), -288, sello('GMA-004411', k), origen, ubicacion.split(',')[0], 40)
  await iniciar(id)
  await avance(p, id, -285, 40, { pesoPromedioKg: 201 }, gps, 1)
  await gastar(p, id, -270, 'Sanidad', 'Vacunas y desparasitación', 9000)
  await gastar(p, id, -240, 'Alimentacion', 'Silo de sorgo y sales, primer semestre', 34000)
  await avance(p, id, -200, 40, { pesoPromedioKg: 265 }, gps, 2)
  const muerte = await reportar(p, id, -180, 'Mortalidad', 1, 'Un novillo murió por timpanismo', 2000)
  await validarIncidencia(p, muerte)
  await avance(p, id, -120, 39, { pesoPromedioKg: 330 }, gps, 3)
  await gastar(p, id, -100, 'ManoDeObra', 'Vaqueros y encargado', 20000)
  await vender(p, id, -40, 'Ganado', 'Frigorífico Oriental', 20, 148000, sello('F-2101', k))
  await gastar(p, id, -35, 'Transporte', 'Flete al frigorífico', 15000)
  await avance(p, id, -30, 19, { pesoPromedioKg: 408 }, gps, 4)
  await vender(p, id, -20, 'Ganado', 'Frigorífico Oriental', 19, 142000, sello('F-2118', k))
  await cerrarCiclo(p, id); await liquidar(id)
  for (const [[inv], cuentaBanco] of aportes.map((a, i) => [a, cuentasBanco[i]])) await cobrar(inv, id, cuentaBanco)
  listo(`${nombre}: liquidado`)
}

/** En liquidación: aprobada; los inversionistas de «cobran» ya dieron su conformidad, el resto falta (cobro en vivo). */
async function enLiquidacion(k, p, nombre, ubicacion, aportes, cobran = []) {
  const id = await publicado(p, 'lecheria', { nombre, ubicacion, montoRequeridoBs: 180000, financiamientoMinimoBs: 120000, vacasEnOrdeno: 20, litrosPorDia: 240 }, 'Medio', riesgosLeche, supuestosLeche)
  await aportar(id, aportes)
  await trasladar(await comprar(id, -330, 'Cabaña El Carmen', 20, 420, 130000, sello('EC-01 a EC-20', k)), -329, sello('GMA-004502', k), 'Warnes', ubicacion.split(',')[0], 20)
  await iniciar(id)
  await gastar(p, id, -300, 'Alimentacion', 'Balanceado y pastura', 42000)
  for (const [n, l] of [[-320, 236], [-230, 252], [-140, 247], [-50, 241]]) await avance(p, id, n, 20, { litrosPorDia: l }, [-16.9052, -62.6183], Math.abs(n))
  const leche = (fecha, n) => vender(p, id, fecha, 'Leche', 'Planta PIL Santa Cruz', 21500, 90300, sello(`L-30${n}`, k))
  await leche(-270, 1)
  await gastar(p, id, -200, 'Alimentacion', 'Balanceado, segundo trimestre', 70000)
  await leche(-180, 2)
  await gastar(p, id, -120, 'ManoDeObra', 'Ordeñadores, primer semestre', 75000)
  await leche(-90, 3)
  await gastar(p, id, -80, 'Sanidad', 'Veterinario y control de mastitis', 14000)
  await gastar(p, id, -60, 'Alimentacion', 'Balanceado, último trimestre', 72000)
  await leche(-25, 4)
  await gastar(p, id, -20, 'ManoDeObra', 'Ordeñadores, segundo semestre', 70000)
  await vender(p, id, -10, 'Ganado', 'Remate Fexpocruz', 20, 128000, sello('R-0917', k))
  await cerrarCiclo(p, id); await liquidar(id)
  for (const [inv, cuentaBanco] of cobran) await cobrar(inv, id, cuentaBanco)
  listo(`${nombre}: en liquidación`)
}

/** Vendido: el analista calcula y aprueba en vivo. */
async function vendido(k, p, nombre, ubicacion, gps, aportes) {
  const id = await publicado(p, 'engorde', { nombre, ubicacion, montoRequeridoBs: 120000, financiamientoMinimoBs: 90000, cantidadAnimales: 20, costosEstimadosBs: 38000 })
  await aportar(id, aportes)
  await trasladar(await comprar(id, -260, 'Estancia La Esperanza', 20, 205, 81000, sello('LE-01 a LE-20', k)), -259, sello('GMA-004733', k), 'San Carlos', ubicacion.split(',')[0], 20)
  await iniciar(id)
  await avance(p, id, -250, 20, { pesoPromedioKg: 206 }, gps, 5)
  await gastar(p, id, -200, 'Alimentacion', 'Pastura y sales', 26000)
  await avance(p, id, -90, 20, { pesoPromedioKg: 340 }, gps, 6)
  await gastar(p, id, -60, 'Sanidad', 'Vacunas', 5000)
  await vender(p, id, -6, 'Ganado', 'Frigorífico Oriental', 20, 139000, sello('F-2203', k))
  await cerrarCiclo(p, id)
  listo(`${nombre}: vendido`)
}

/** En ejecución: avances buenos, uno observado (error de balanza) y una incidencia abierta.
 *  seguro: 'validada' deja además una incidencia validada sin reclamo; 'reclamo', una con el reclamo presentado. */
async function enEjecucion(k, p, nombre, ubicacion, origen, gps, aportes, seguro) {
  const id = await publicado(p, 'engorde', { nombre, ubicacion, montoRequeridoBs: 180000, financiamientoMinimoBs: 130000, cantidadAnimales: 30, costosEstimadosBs: 58000 })
  await aportar(id, aportes)
  await trasladar(await comprar(id, -95, 'Hacienda San Antonio', 30, 200, 121000, sello('SA-201 a SA-230', k)), -94, sello('GMA-005120', k), origen, ubicacion.split(',')[0], 30)
  await iniciar(id)
  await avance(p, id, -90, 30, { pesoPromedioKg: 202 }, gps, 8)
  await gastar(p, id, -70, 'Alimentacion', 'Silo de maíz', 14000)
  await avance(p, id, -60, 30, { pesoPromedioKg: 228 }, gps, 9)
  await gastar(p, id, -45, 'Sanidad', 'Desparasitación', 3200)
  let vivas = 30
  if (seguro) {
    const muerte = await reportar(p, id, -40, 'Mortalidad', 1, 'Un novillo murió por un rayo durante la tormenta', 1500)
    await validarIncidencia(p, muerte)
    if (seguro === 'reclamo') await reclamarSeguro(muerte, sello('POL-77120', k), 6800)
    vivas = 29
  }
  await avance(p, id, -30, vivas, { pesoPromedioKg: 256 }, gps, 10)
  await avance(p, id, -4, vivas, { pesoPromedioKg: 331 }, gps, 11) // error de balanza: queda observado
  await reportar(p, id, -2, 'Enfermedad', 2, 'Dos novillos con cojera; se aislaron en el corral', 650)
  listo(`${nombre}: en ejecución${seguro ? ` (incidencia validada${seguro === 'reclamo' ? ' con reclamo al seguro' : ''})` : ''}`)
  return id
}

/** Lechería en ejecución con un salto de litros mayor al 30 %: el último control queda observado (RF-19). */
async function lecheriaEnEjecucion(k, p, nombre, ubicacion, aportes) {
  const id = await publicado(p, 'lecheria', { nombre, ubicacion, montoRequeridoBs: 150000, financiamientoMinimoBs: 100000, vacasEnOrdeno: 18, litrosPorDia: 216 }, 'Medio', riesgosLeche, supuestosLeche)
  await aportar(id, aportes)
  await trasladar(await comprar(id, -80, 'Cabaña El Carmen', 18, 410, 115000, sello('EC-21 a EC-38', k)), -79, sello('GMA-005288', k), 'Warnes', ubicacion.split(',')[0], 18)
  await iniciar(id)
  const gps = [-17.7615, -63.0469]
  await avance(p, id, -75, 18, { litrosPorDia: 214 }, gps, 13)
  await gastar(p, id, -60, 'Alimentacion', 'Balanceado lechero', 18000)
  await avance(p, id, -40, 18, { litrosPorDia: 228 }, gps, 14)
  await avance(p, id, -3, 18, { litrosPorDia: 312 }, gps, 15) // +37 %: queda observado
  listo(`${nombre}: lechería en ejecución con un control observado`)
}

/** En compra y traslado. conLote: la compra ya está y falta la guía GMA; sin lote, falta todo. */
async function enCompra(k, p, nombre, ubicacion, aportes, conLote) {
  const id = await publicado(p, 'engorde', { nombre, ubicacion, montoRequeridoBs: 90000, financiamientoMinimoBs: 60000, cantidadAnimales: 15, costosEstimadosBs: 28000 })
  await aportar(id, aportes)
  if (conLote) await comprar(id, -3, 'Estancia El Trébol', 15, 198, 59400, sello('ET-01 a ET-15', k))
  listo(`${nombre}: en compra y traslado${conLote ? ', falta la guía' : ', falta la compra'}`)
}

/** En financiamiento cerca del mínimo: una inversión en vivo lo completa y se puede adelantar el cierre. */
async function cercaDelMinimo(p, nombre, ubicacion, aportes, riesgo = 'Bajo') {
  const id = await publicado(p, 'engorde', { nombre, ubicacion, montoRequeridoBs: 240000, financiamientoMinimoBs: 160000, cantidadAnimales: 40, costosEstimadosBs: 76000 }, riesgo)
  await aportar(id, aportes)
  listo(`${nombre}: en financiamiento, a Bs ${160000 - aportes.reduce((s, [, m]) => s + m, 0)} del mínimo`)
}

// ---- 1. Liquidados: el primero es el ejemplo de la guía ----
await liquidado(0, marta, 'Engorde Pailón Norte', 'Pailón, Santa Cruz', 'San Ignacio de Velasco', [-17.6592, -62.7197],
  [[carla, 137600], [lucia, 100000], [diego, 2400]], ['4010557788', '1000234567', '4010998877'])
await liquidado(1, rosa, 'Engorde Mineros', 'Mineros, Santa Cruz', 'San Ignacio de Velasco', [-17.1178, -63.2306],
  [[andres, 120000], [valeria, 80000], [fernando, 40000]], ['4010221133', '1000556677', '4010443322'])

// ---- 2. En liquidación: Diego tiene un cobro pendiente en cada uno (cobro en vivo, reclamo y pago fallido con 0000) ----
await enLiquidacion(0, jorge, 'Tambo San Julián', 'San Julián, Santa Cruz', [[lucia, 150000], [diego, 30000]], [[lucia, '1000234567']])
await enLiquidacion(1, pedro, 'Tambo Portachuelo', 'Portachuelo, Santa Cruz', [[andres, 80000], [diego, 60000], [valeria, 40000]])
await enLiquidacion(2, rosa, 'Tambo Buena Vista', 'Buena Vista, Santa Cruz', [[fernando, 90000], [diego, 50000], [carla, 40000]], [[fernando, '4010443322']])

// ---- 3. Vendidos: el analista calcula y aprueba en vivo ----
await vendido(0, marta, 'Engorde Yapacaní', 'Yapacaní, Santa Cruz', [-17.4031, -63.8847], [[carla, 80000], [diego, 40000]])
await vendido(1, jorge, 'Engorde San Pedro', 'San Pedro, Santa Cruz', [-16.8167, -63.5167], [[andres, 70000], [lucia, 50000]])
await vendido(2, pedro, 'Engorde Fernández Alonso', 'Fernández Alonso, Santa Cruz', [-16.9333, -63.3167], [[valeria, 60000], [carla, 60000]])

// ---- 4. En ejecución: todos de Marta, la cuenta del celular ----
await enEjecucion(0, marta, 'Engorde Chiquitania', 'San Ignacio de Velasco, Santa Cruz', 'Concepción', [-16.3734, -60.9608], [[carla, 110000], [diego, 70000]])
await enEjecucion(1, marta, 'Engorde Concepción', 'Concepción, Santa Cruz', 'San Ignacio de Velasco', [-16.1333, -62.0250], [[andres, 100000], [lucia, 80000]], 'validada')
await enEjecucion(2, marta, 'Engorde San Javier', 'San Javier, Santa Cruz', 'Concepción', [-16.2747, -62.5072], [[fernando, 120000], [carla, 60000]], 'reclamo')
await lecheriaEnEjecucion(0, jorge, 'Tambo El Torno', 'El Torno, Santa Cruz', [[diego, 90000], [valeria, 60000]])

// ---- 5. En compra y traslado: con la compra hecha (falta la guía) y sin compra ----
await enCompra(0, jorge, 'Recría Cuatro Cañadas', 'Cuatro Cañadas, Santa Cruz', [[lucia, 90000]], true)
await enCompra(1, rosa, 'Recría San Ramón', 'San Ramón, Santa Cruz', [[andres, 50000], [carla, 40000]], true)
await enCompra(2, pedro, 'Recría Guarayos', 'Ascensión de Guarayos, Santa Cruz', [[valeria, 90000]], true)
await enCompra(3, marta, 'Recría La Guardia', 'La Guardia, Santa Cruz', [[fernando, 60000], [diego, 30000]], false)
await enCompra(4, jorge, 'Recría Saavedra', 'Saavedra, Santa Cruz', [[lucia, 45000], [andres, 45000]], false)

// ---- 6. En financiamiento: tres cerca del mínimo (invertir y adelantar el cierre) y variedad para el catálogo ----
await cercaDelMinimo(jorge, 'Engorde Okinawa', 'Okinawa Uno, Santa Cruz', [[carla, 95000], [lucia, 60000]])
await cercaDelMinimo(rosa, 'Engorde Colpa Bélgica', 'Colpa Bélgica, Santa Cruz', [[andres, 90000], [valeria, 62000]])
await cercaDelMinimo(pedro, 'Engorde Puerto Pailas', 'Puerto Pailas, Santa Cruz', [[fernando, 100000], [diego, 55000]], 'Medio')
const santaRosa = await publicado(jorge, 'lecheria', { nombre: 'Tambo Santa Rosa', ubicacion: 'Santa Rosa del Sara, Santa Cruz', montoRequeridoBs: 150000, financiamientoMinimoBs: 100000, vacasEnOrdeno: 18, litrosPorDia: 216, inversionMinimaBs: 2000 }, 'Alto', 'Predio alquilado, poca experiencia en lechería y precio del litro variable.', { rendimientoPct: 44, costosPct: 30, mortalidadPct: 2, variacionPct: 15 })
await invertir(carla, santaRosa, 12000)
const samaipata = await publicado(rosa, 'lecheria', { nombre: 'Tambo Samaipata', ubicacion: 'Samaipata, Santa Cruz', montoRequeridoBs: 130000, financiamientoMinimoBs: 90000, vacasEnOrdeno: 16, litrosPorDia: 190 }, 'Bajo', riesgosLeche, supuestosLeche)
await invertir(valeria, samaipata, 30000)
await publicado(pedro, 'engorde', { nombre: 'Engorde San José de Chiquitos', ubicacion: 'San José de Chiquitos, Santa Cruz', montoRequeridoBs: 200000, financiamientoMinimoBs: 140000, cantidadAnimales: 35, costosEstimadosBs: 66000 }, 'Medio')
listo('Tambo Santa Rosa, Tambo Samaipata y Engorde San José de Chiquitos: en financiamiento')

// ---- 7. Cerrados sin fondos (fechas-demo.sql pone su fecha en el pasado y la API los cierra sola) ----
const ascension = await publicado(jorge, 'engorde', { nombre: 'Engorde Ascensión', ubicacion: 'Ascensión de Guarayos, Santa Cruz', montoRequeridoBs: 300000, financiamientoMinimoBs: 210000, cantidadAnimales: 50, costosEstimadosBs: 95000 }, 'Alto')
await invertir(carla, ascension, 25000); await invertir(diego, ascension, 15000)
const suarez = await publicado(rosa, 'engorde', { nombre: 'Engorde Puerto Suárez', ubicacion: 'Puerto Suárez, Santa Cruz', montoRequeridoBs: 250000, financiamientoMinimoBs: 180000, cantidadAnimales: 42, costosEstimadosBs: 80000 }, 'Alto')
await invertir(andres, suarez, 20000); await invertir(lucia, suarez, 18000)
listo('Engorde Ascensión y Engorde Puerto Suárez: cerrarán sin fondos')

// ---- 8. Antes de publicar: en revisión, observados, rechazado y un borrador ----
for (const [p, tipo, datos] of [
  [marta, 'lecheria', { nombre: 'Lechería Cotoca', ubicacion: 'Cotoca, Santa Cruz', montoRequeridoBs: 160000, financiamientoMinimoBs: 110000, vacasEnOrdeno: 19, litrosPorDia: 228 }],
  [rosa, 'engorde', { nombre: 'Engorde Comarapa', ubicacion: 'Comarapa, Santa Cruz', montoRequeridoBs: 140000, financiamientoMinimoBs: 95000, cantidadAnimales: 24, costosEstimadosBs: 45000 }],
  [pedro, 'lecheria', { nombre: 'Tambo Vallegrande', ubicacion: 'Vallegrande, Santa Cruz', montoRequeridoBs: 120000, financiamientoMinimoBs: 85000, vacasEnOrdeno: 15, litrosPorDia: 170 }],
  [jorge, 'engorde', { nombre: 'Engorde Charagua', ubicacion: 'Charagua, Santa Cruz', montoRequeridoBs: 170000, financiamientoMinimoBs: 115000, cantidadAnimales: 28, costosEstimadosBs: 54000 }],
]) await enviar(p, await ficha(p, tipo, datos))
for (const [p, nombre, ubicacion, decision, observaciones] of [
  [jorge, 'Engorde Montero', 'Montero, Santa Cruz', 'Observar', 'Detalla el plan de alimentación para la época seca.'],
  [jorge, 'Cría Roboré', 'Roboré, Santa Cruz', 'Rechazar', 'El predio no tiene agua todo el año.'],
  [rosa, 'Engorde Camiri', 'Camiri, Santa Cruz', 'Observar', 'Adjunta el plan sanitario y el calendario de vacunas.'],
]) {
  const id = await ficha(p, 'engorde', { nombre, ubicacion, montoRequeridoBs: 120000, financiamientoMinimoBs: 80000, cantidadAnimales: 20, costosEstimadosBs: 39000 })
  await enviar(p, id)
  await pedir(analista.token, `/analista/proyectos/${id}/decision`, { cuerpo: { decision, observaciones, ...visita, aguaSuficiente: decision !== 'Rechazar', pasturaSuficiente: false } })
}
await ficha(pedro, 'engorde', { nombre: 'Engorde Lagunillas', ubicacion: 'Lagunillas, Santa Cruz', montoRequeridoBs: 110000, financiamientoMinimoBs: 75000, cantidadAnimales: 18, costosEstimadosBs: 35000 })
listo('4 en revisión, Engorde Montero y Engorde Camiri observados, Cría Roboré rechazado y Engorde Lagunillas en borrador')

// ---- 9. Cuentas para los flujos alternos ----
for (const [nombre, correo, rol] of [
  ['Sofía Vargas Cuéllar', 'sofia.vargas@p11.local', 'Inversionista'],
  ['Luis Chávez Roca', 'luis.chavez@p11.local', 'Productor'],
  ['Ana Coimbra Durán', 'ana.coimbra@p11.local', 'Inversionista'],
]) await cuenta(nombre, correo, rol, 'selfie-revision.png')
listo('3 verificaciones de identidad en revisión manual (RF-04)')
for (const [nombre, correo] of [['Hugo Montaño Rivero', 'hugo.montano@p11.local'], ['Elena Soliz Moreno', 'elena.soliz@p11.local']])
  await documentosPredio(await cuenta(nombre, correo, 'Productor'), false)
listo('2 productores con el RUNSA y el título esperando al analista (RF-05)')
for (const n of [1, 2, 3]) await registrar(`Cuenta de bloqueo ${n}`, `bloqueo${n}@p11.local`, 'Inversionista')
listo('3 cuentas para mostrar el bloqueo al 5.º intento (RF-02)')
await registrar('Raúl Peña Cuéllar', 'raul.pena@p11.local', 'Inversionista')
listo('Raúl Peña: inversionista sin verificar (no puede invertir)')

console.log(`\nClave de todas las cuentas: ${CLAVE}`)
console.log('Productores: marta.rojas, jorge.vaca, rosa.antelo, pedro.justiniano · Inversionistas: carla.mendez, diego.flores, lucia.camacho, andres.salvatierra, valeria.paz, fernando.ribera (todas @p11.local)')
