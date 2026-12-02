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
- **Con datos de la feria:** la base `P11Feria` tiene un proyecto en ejecución de `marta.rojas@p11.local` (clave `Prueba.p11-2026`). Para usarla, arrancar la API con `ConnectionStrings__Principal` apuntando a esa base (ver `tools/datos-demo/feria.sh`). Ojo: `feria.sh` arranca la API con el perfil `https`, y ahí el puerto 5080 responde 307 hacia 7080, así que la app no conecta. Para probar la app con esa base, apagar esa API (`fuser -k 7080/tcp`) y arrancarla con `--launch-profile http`.

### Cómo probar el modo sin señal

1. Iniciar sesión como productor y abrir «Mis proyectos» con red (así queda la copia local).
2. Activar el modo avión, registrar un avance y comprobar que aparece «Pendiente de envío» en «Avances».
3. Quitar el modo avión: el avance pasa a «Enviado» una sola vez, y el analista lo ve en la web.
