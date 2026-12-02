// Las cámaras de hoy sacan fotos de más de 5 MB, el máximo que recibe la API. Se achican en el equipo antes de
// guardarlas o enviarlas: además ocupan menos en la cola sin señal (RNF-04) y suben más rápido con 4G.

const LIMITE_BYTES = 1_500_000
const LADO_MAXIMO = 2000

/** Devuelve la foto achicada, o el mismo archivo si ya es liviano o no es una foto. */
export async function achicarFoto(archivo) {
  if (!archivo?.type.startsWith('image/') || archivo.size <= LIMITE_BYTES) return archivo
  try {
    const imagen = await createImageBitmap(archivo)
    const escala = Math.min(1, LADO_MAXIMO / Math.max(imagen.width, imagen.height))
    const lienzo = document.createElement('canvas')
    lienzo.width = Math.round(imagen.width * escala)
    lienzo.height = Math.round(imagen.height * escala)
    lienzo.getContext('2d').drawImage(imagen, 0, 0, lienzo.width, lienzo.height)
    imagen.close()
    const jpeg = await new Promise((bien) => lienzo.toBlob(bien, 'image/jpeg', 0.82))
    if (!jpeg || jpeg.size >= archivo.size) return archivo
    return new File([jpeg], archivo.name.replace(/\.\w+$/, '') + '.jpg', { type: 'image/jpeg' })
  } catch {
    return archivo // si no se puede leer, que la API diga por qué
  }
}
