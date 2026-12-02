// Service worker (RNF-04, RNF-08): guarda la aplicación para que abra sin señal. Los datos de la API no se guardan acá:
// los avances pendientes viven en IndexedDB (src/colaAvances.js) y lo demás se pide siempre al servidor.
const CACHE = 'bovium-v1'

// Al instalarse guarda la página y los archivos que ella pide (sus nombres cambian en cada compilación).
self.addEventListener('install', (evento) => {
  evento.waitUntil(
    (async () => {
      const cache = await caches.open(CACHE)
      const pagina = await fetch('/', { cache: 'no-store' })
      const html = await pagina.clone().text()
      const archivos = [...html.matchAll(/(?:src|href)="(\/[^"]+)"/g)].map((m) => m[1])
      await cache.put('/', pagina)
      await cache.addAll(archivos)
      // Las fuentes las pide la hoja de estilos.
      for (const css of archivos.filter((a) => a.endsWith('.css'))) {
        const texto = await (await cache.match(css)).text()
        const fuentes = [...texto.matchAll(/url\((\/[^)]+\.woff2)\)/g)].map((m) => m[1]).filter((f) => f.includes('latin-') && !f.includes('latin-ext'))
        await Promise.allSettled([...new Set(fuentes)].map((f) => cache.add(f)))
      }
      await self.skipWaiting()
    })(),
  )
})

self.addEventListener('activate', (evento) => {
  evento.waitUntil(
    (async () => {
      for (const nombre of await caches.keys()) if (nombre !== CACHE) await caches.delete(nombre)
      await self.clients.claim()
    })(),
  )
})

// Primero la red (así siempre se ve la última versión) y, si no hay, lo guardado.
self.addEventListener('fetch', (evento) => {
  const url = new URL(evento.request.url)
  if (evento.request.method !== 'GET' || url.origin !== location.origin || url.pathname.startsWith('/api')) return
  evento.respondWith(
    (async () => {
      const cache = await caches.open(CACHE)
      try {
        const respuesta = await fetch(evento.request)
        if (respuesta.ok) cache.put(evento.request.mode === 'navigate' ? '/' : evento.request, respuesta.clone())
        return respuesta
      } catch {
        return (await cache.match(evento.request.mode === 'navigate' ? '/' : evento.request)) ?? Response.error()
      }
    })(),
  )
})
