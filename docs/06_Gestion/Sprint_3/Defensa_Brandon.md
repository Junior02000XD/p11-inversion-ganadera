# Defensa de Brandon — inversión, avances e incidencias

## Inversión (RF-13 a RF-16)

«La inversión empieza cuando la persona elige un proyecto publicado y reserva un monto. La API valida que su identidad esté verificada, que alcance el mínimo y que quede cupo. Luego el inversionista acepta contrato y riesgos; el sistema envía un código de un solo uso al correo y guarda quién firmó y cuándo. Con el contrato firmado puede generar el QR simulado. Al confirmar el pago, la API registra su participación y emite una constancia para su portafolio. El resultado depende del ciclo productivo y no está garantizado.»

**Demostración:** catálogo → reservar → aceptar contrato → solicitar e ingresar OTP → QR → confirmar pago → portafolio y constancia.

## Avances (RF-18 y RF-19, RNF-04)

«El productor registra un control del proyecto en ejecución. En engorde informa cabezas y peso promedio; en lechería, cabezas y litros por día. Adjunta una foto y la ubicación del predio. Si está sin señal, la PWA conserva el registro en IndexedDB con un identificador propio y lo envía al recuperar conexión; ese identificador evita duplicados.

La API compara el dato con las existencias y el último control válido. Un cambio de litros mayor al 30 %, una diferencia en cabezas o una fecha anterior quedan observados. El analista revisa el motivo y puede validar o descartar el avance; los observados o descartados no se usan como referencia para el siguiente control.»

**Demostración:** registrar un avance desde el Android conectado, aceptar el permiso de ubicación y verificar que la medición se guarda. No mostrar ni subir coordenadas reales en las capturas del pull request. Para el caso de litros, comparar dos controles de lechería separados por más de 30 %.

## Incidencias (RF-20 y RF-21)

«El productor reporta una incidencia con tipo, fecha, cantidad de cabezas afectadas, descripción y evidencia. El sistema avisa a los inversionistas del proyecto. El analista solicita un certificado o informe y luego valida o descarta el reporte. Si lo valida, las cabezas perdidas y los gastos extraordinarios repercuten en las existencias y las cuentas. Cuando corresponde, el analista inicia un reclamo al seguro y registra la respuesta de la aseguradora; una indemnización entra en las cuentas del proyecto.»

**Demostración:** reportar incidencia → consultar aviso → solicitar informe → adjuntar certificado → resolver → revisar el efecto en el expediente/cuentas. Para seguro, presentar el reclamo y registrar una respuesta simulada.

## Respuestas de la API en Swagger

«Las rutas protegidas documentan 401 cuando falta o no sirve el token y 403 cuando el rol no puede ejecutar la operación. Las rutas que buscan un proyecto, avance, lote, gasto, venta, incidencia, pago o documento por identificador documentan 404 cuando no existe o no es visible para esa persona.»

**Comprobación:** abrir `/swagger`, revisar las respuestas de las rutas de avances, compras, cuentas, expedientes, incidencias, liquidaciones y rondas. En **Try it out**, se puede comprobar una ruta protegida sin token (401), con un rol distinto al permitido (403), y con un identificador inexistente (404).

## Comprobación de cámara y GPS en Android

Con el teléfono conectado por USB y la depuración USB habilitada:

```powershell
adb reverse tcp:5173 tcp:5173
cd apps/web
npm run demo
```

En el navegador del teléfono abrir `http://localhost:5173`, entrar como Productor y registrar un avance tomando una foto y permitiendo la ubicación. Anotar en el pull request el modelo, Android, navegador y resultado, sin adjuntar coordenadas reales. **Registro de prueba física:** pendiente de completar con el dispositivo conectado.
