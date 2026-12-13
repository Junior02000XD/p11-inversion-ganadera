# Bovium: cliente Android (Java nativo)

App nativa para el **productor en el campo** y el **inversionista**. Consume la misma API que la web (`apps/api`), con JWT. Analistas y administradores siguen usando la web.

| Rol | Pantalla | Requisito |
|---|---|---|
| Todos | Iniciar sesión: avisa los intentos restantes y el bloqueo de 15 min | RF-02 |
| Productor | Mis proyectos (en ejecución; se guardan para abrirlos sin señal) | RF-18 |
| Productor | Registrar avance: cabezas, peso o litros según la línea, foto (cámara o galería) y GPS | RF-18 |
| Productor | Avances: cola del celular (pendiente / enviado / rechazado) y «Enviar ahora» | RNF-04 |
| Inversionista | Catálogo y detalle con barra de financiamiento y riesgos | RF-11, RNF-06 |
| Inversionista | Simulador con supuestos propios (deslizadores, recalcula solo) | RF-12 |
| Inversionista | Mis inversiones (portafolio) | RF-26 |

Se hacen en la web: registro con OTP, verificación de identidad, invertir (reserva, contrato y pago), liquidaciones, incidencias y todo lo del analista y el administrador.

## Stack

Java 17, `minSdk 29` (Android 10, RNF-08), `targetSdk 36`, AGP 9.3 / Gradle 9.5.

- **Interfaz:** Material 3 (Views).
- **Arquitectura:** ViewModel + LiveData y Navigation, en una sola Activity.
- **Datos y sincronización:** Retrofit + OkHttp (red), Room (base local) y WorkManager (envío en segundo plano).
- **Sin Hilt ni Play Services:** la inyección es manual (`di/Contenedor`) y el GPS sale de `LocationManagerCompat`.

## Arquitectura (MVVM + Repository)

```
ui/ (Fragment + ViewModel, LiveData) ──> data/repository (interfaces)
                                          ├─ data/remote  Retrofit: ApiBovium, interceptores, LectorErrores
                                          └─ data/local   Room: avances_pendientes, proyectos_cache
sync/SubirAvancesWorker (WorkManager, con red) ──> AvancesRepositorio.enviarPendientes()
di/Contenedor: arma todo una vez (BoviumApp)      core/: Resultado, Sesion, Fotos
```

- La UI depende solo de las interfaces de `data/repository`. Los repositorios son bloqueantes: los ViewModels los llaman en `Contenedor.ejecutor()` y publican con `postValue`.
- `Resultado<T>` es lo único que ve la UI: éxito, error de la API (con errores por campo) o sin conexión.
- `LectorErrores` traduce los tres formatos de error de la API: `{mensaje}`, `ValidationProblemDetails` y `LoginFallido`.

**Patrones a la vista:**

| Patrón | Dónde |
|---|---|
| Repository | `data/repository` |
| Singleton | `BaseLocal` y el `Contenedor` único |
| Observer | LiveData |
| Adapter | `LectorErrores` y los adaptadores de RecyclerView |
| Factory Method | `FormularioAvance.para(linea)`: Engorde pide peso y Lechería, litros, como el Factory de RF-07 en la API |

### Registro sin señal (RNF-04)

Es lo mismo que hace `apps/web/src/colaAvances.js`, con Room en lugar de IndexedDB:

1. Guardar un avance le asigna un **UUID creado en el celular**, copia la foto a `files/avances/` y deja una fila `Pendiente` en Room.
2. Después programa el trabajo único `subir-avances` de WorkManager, que corre cuando hay red y reintenta con espera exponencial.
3. Lo que puede responder la API:

| Respuesta | Qué pasa |
|---|---|
| 201, o 200 si el id ya existía (la API no lo guarda dos veces) | `Enviado`, con el estado que dio el servidor (Aceptado u Observado). Se borra la foto local. |
| 400, 404 o 409 | `Rechazado`, con el mensaje. |
| Sin red o 5xx | Queda `Pendiente` y se reintenta. |
| 401 | Queda `Pendiente`; se vuelve a mandar al iniciar sesión. |

4. Las fotos se achican como en `apps/web/src/fotos.js`: si pasan de 1,5 MB, a 2000 px de lado mayor en JPEG al 82 %. La API acepta hasta 5 MB.

## Compilar y probar

```bash
cd apps/android
export JAVA_HOME=/usr/lib/jvm/java-17-openjdk-amd64   # Java 17
./gradlew testDebugUnitTest assembleDebug              # 43 pruebas + APK
```

Hace falta el Android SDK (`local.properties` con `sdk.dir`, o la variable `ANDROID_HOME`). Las pruebas son de JVM: red con MockWebServer, cola con un DAO falso, validaciones, formatos y medidas de foto.

### Conectar con la API local

La app usa `http://localhost:5080/` por defecto: la API con el perfil `http`, que no redirige a HTTPS.

```bash
docker compose up -d --wait
dotnet run --project apps/api --launch-profile http
adb reverse tcp:5080 tcp:5080                          # celular por USB
adb install -r apps/android/app/build/outputs/apk/debug/app-debug.apk
```

- **Emulador:** `./gradlew assembleDebug -PboviumApiUrl=http://10.0.2.2:5080/`.
- **HTTP sin cifrar:** solo se permite hacia `localhost` y `10.0.2.2` (`res/xml/network_security_config.xml`).
- **Con los datos de la demo:** `tools/datos-demo/feria.sh` levanta la API con el perfil `http` sobre la base `P11Feria` y, si hay un celular por USB, hace el `adb reverse` de los puertos 5080 y 5173. Las cuentas usan la clave `Vaca.1234`. `marta.rojas@p11.local` tiene tres engordes en ejecución, y `carla.mendez@p11.local` es una inversionista con portafolio.

### Cómo probar el modo sin señal

Con el celular por USB, el modo avión no corta la conexión: `adb reverse` va por el cable. Para simular la falta de señal:

1. Iniciar sesión como productor y abrir «Mis proyectos» con conexión (así queda la copia local).
2. Cortar la API: `adb reverse --remove tcp:5080`. Las conexiones ya abiertas siguen vivas, así que hay que cerrar y volver a abrir la app (o `adb shell am force-stop bo.bovium.app`).
3. Registrar un avance: aparece «Pendiente de envío» en «Avances», y «Enviar ahora» no lo saca de la cola.
4. Volver a conectar con `adb reverse tcp:5080 tcp:5080` y tocar «Enviar ahora»: pasa a «Enviado» una sola vez, aunque se toque dos veces, y el analista lo ve en la web.

Con la API publicada y el celular por Wi-Fi o datos, el modo avión sí sirve.

### Prueba en el teléfono (13/12/2026)

Hecha en un Infinix HOT 60 Pro (Android 16) contra `P11Feria`. Capturas en `docs/06_Gestion/Android/capturas/`.

| Qué | Resultado |
|---|---|
| Iniciar sesión como productor y como inversionista | Bien |
| Bloqueo al 5.º intento (`bloqueo1@p11.local`) | Avisa los intentos que quedan; al 5.º bloquea, la clave correcta no entra y llega el correo |
| Proyectos en ejecución del productor | Bien, también sin conexión (copia local) |
| Avance en línea con foto de la cámara y ubicación | Aceptado; la foto llega achicada (0,4 MB) |
| Ubicación bajo techo | Arreglado: antes solo se pedía al GPS, que adentro no tiene señal. Ahora prueba fused, GPS y red, y al final la última posición conocida (llegó en 7 s) |
| Avance sin señal, «Enviar ahora» sin y con conexión | Queda pendiente; al reconectar se envía una sola vez |
| Catálogo | Arreglado: la lista no tenía `layoutManager` y salía vacía (igual que «Mis inversiones») |
| Simulador | Los tres escenarios coinciden con la API |
| Portafolio | Los totales coinciden con la API |

La captura del inicio de sesión con el teclado de la contraseña abierto salió en negro, por eso el bloqueo no tiene captura.
