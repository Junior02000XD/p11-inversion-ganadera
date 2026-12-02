/** Reduce la foto antes de guardarla en el almacenamiento del navegador del celular. */
export async function fotoReducida(archivo) {
  if (!archivo) return null
  const imagen = await createImageBitmap(archivo)
  const escala = Math.min(1, 1280 / Math.max(imagen.width, imagen.height))
  const lienzo = document.createElement('canvas')
  lienzo.width = Math.round(imagen.width * escala)
  lienzo.height = Math.round(imagen.height * escala)
  lienzo.getContext('2d').drawImage(imagen, 0, 0, lienzo.width, lienzo.height)
  imagen.close()
  return lienzo.toDataURL('image/jpeg', 0.68)
}
