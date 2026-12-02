# Bovium: cliente Android — Java nativo

Stack decidido (05/11/2026): **Java** con Retrofit (consumo de la API), Room (base local) y WorkManager (sincronización).

Pendiente. El registro sin señal (RNF-04) lo cubre hoy la web instalable. La app hará lo mismo con Room en lugar de IndexedDB y el mismo id creado en el celular (`POST /api/avances/{proyectoId}`). Consume la misma API que el web (`apps/api`), con autenticación JWT.
