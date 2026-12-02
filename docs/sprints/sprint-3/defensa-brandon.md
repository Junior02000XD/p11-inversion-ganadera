# Preparación de Brandon: inversiones, avances e incidencias

## Alcance que muestra esta copia

La lista de trabajo de Brandon pide documentar 401, 403 y 404 en Swagger, probar avances y demostrar cámara y GPS desde un celular; también pide defender inversión, avances e incidencias. El README del Sprint 3 adjunto describe un sprint más amplio (incluye compra, traslado, expediente y liquidación), pero ese plan no forma parte de esta tarea concreta.

En esta copia, inversión sí usa la API. Avances e incidencias siguen siendo una demostración web local: guardan información en el navegador del dispositivo, con foto reducida y ubicación si se concedió permiso. La API de avances/incidencias y la aplicación Android nativa todavía no existen; por eso la cola no afirma que sincronizó con un servidor.

## Guion breve para exponer

### Inversión

«El inversionista reserva un monto de un proyecto publicado. El sistema verifica identidad, mínimo y cupo. Después acepta el contrato y los riesgos con un código enviado al correo; recién entonces se habilita el pago QR simulado. Si el pago se confirma, se registra la participación y se emite una constancia. El monto y el estado se consultan en el portafolio. No se promete una rentabilidad garantizada.»

Demostración: entrar como inversionista, abrir el catálogo y reservar; aceptar riesgos, solicitar el OTP en Mailpit, firmar, generar el QR y confirmar el pago. Mostrar la participación/constancia.

### Avances

«El productor registra cabezas vivas, peso, observaciones, foto y ubicación GPS opcional. En esta versión de demostración el registro queda en el almacenamiento local del navegador para conservarlo en el celular. La lista lo mantiene como pendiente. La API todavía no recibe ni sincroniza avances; no presentar el botón o la cola como una sincronización real.»

### Incidencias

«El productor describe el tipo de incidencia y adjunta una evidencia. Puede registrar la ubicación con permiso del GPS. La pantalla local conserva el reporte para mostrarlo en la lista. El seguimiento de analista y la persistencia central todavía requieren los endpoints del Sprint 3.»

## Pruebas manuales de avances e incidencias

1. En un celular Android, abrir el sitio por HTTPS o `localhost`; iniciar sesión como Productor.
2. En **Avance**, enviar el formulario vacío: deben aparecer los mensajes de campos obligatorios. Completar cabezas y peso y guardarlo.
3. En **Sincronización**, comprobar que el avance figura como Pendiente. Recargar la página y comprobar que sigue ahí; pulsar **Sincronizar ahora** y verificar que el mensaje aclara que la API aún no está disponible.
4. Volver a **Avance**, usar **Tomar o elegir foto** y comprobar que el navegador abre la cámara o el selector. La foto se reduce y queda en el navegador junto con el registro.
5. Pulsar **Capturar ubicación GPS**, aceptar el permiso del navegador y comprobar que se muestran coordenadas y precisión aproximada. Denegar el permiso y confirmar el mensaje de ayuda.
6. En **Incidencias**, intentar enviar sin foto: debe pedir una evidencia. Luego elegir tipo, describir el evento, adjuntar foto y capturar GPS; guardar y confirmar que el nuevo reporte aparece en la lista después de recargar.
7. Repetir con conectividad desactivada: el guardado local debe funcionar. Cámara y GPS dependen del navegador y sus permisos; ubicación normalmente requiere HTTPS o `localhost`.

## Comprobación de respuestas HTTP en Swagger

- **401 No autenticado:** ejecutar una ruta de `api/inversiones` sin usar **Authorize**.
- **403 Sin permiso:** autorizarse con el token de Productor en `api/inversiones`, o con Inversionista en `api/proyectos`.
- **404 No encontrado:** usar una GUID inexistente en `GET /api/inversiones/{id}` o `GET /api/portafolio/{inversionId}/constancia`.

Swagger documenta estas respuestas a partir de los atributos de los controladores. En `api/inversiones`, el 404 depende de cada operación; 401 y 403 aplican a las rutas protegidas del controlador.
