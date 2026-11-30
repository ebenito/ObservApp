# 04 — Plan de implementación

Orden pensado para que **cada fase deje algo usable el día del eclipse** aunque las siguientes no
lleguen a hacerse. Fechas objetivo: total **2027-08-02**; anular **2028-01-26**.

## Punto de partida en `develop` (verificar al empezar)
- `Pages/Calculadoras/TiemposEclipse/CalculadoraTiemposEclipse.razor` (~1075 líneas): contactos
  locales, temporizador, modo simulación, avisos por voz.
- `Services/Calculadoras/Eclipses/` — `IEclipseCalculatorService` (contactos, `EclipseEventKind`:
  C1, BailyBeadsStart, DiamondRingStart, Maximum, DiamondRingEnd, BailyBeadsEnd, C2, C3, C4, ShadowBands).
- `Services/Calculadoras/ExposicionEclipse/` — `IEclipseExposureCalculatorService` (tabla de exposición por fase).
- `IEclipseAudioService` (TTS en MAUI, beep en Web), `IEclipseNotificationService`.
- Perfil de equipo: `IEquipmentService`, `UserCamera`, `UserTelescope`, `EquipmentOptics`.

## Reglas transversales (de `CLAUDE.md`)
- Lógica en servicios de `ObservApp.Shared` con tests; nada de cálculo en Razor ni ViewModels.
- `Shared` solo conoce interfaces; implementaciones `Maui*`, `Web*`, `Ssr*`.
- Textos con `IStringLocalizer`, claves nuevas en los 8 `.resx` a la vez; errores con claves `*_Error_*`.
- Tiempos con `TimeProvider` inyectado para poder testear la planificación sin esperar.
- Ningún automatismo toca filtros; **la voz siempre suena** aunque falle la automatización.
- No commit/push sin confirmación de Esteban.

---

## Fase 0 — Preparación (½ día)
1. Añadir al catálogo: Canon EOS R6 Mark II, Celestron Evolution 8, Sky-Watcher Skyliner 250P Classic,
   ZWO ASI120MC (ver [03](03_EQUIPO_Y_OPTICA.md)). Actualizar tests del catálogo si procede.
2. Verificar los datos marcados "a verificar" en [03](03_EQUIPO_Y_OPTICA.md) (fichas oficiales de Canon/ZWO).
3. Confirmar con la calculadora de la app la ubicación de observación prevista y los contactos.

**Aceptación:** catálogo actualizado y tests en verde; lista de verificación completada.

---

## Fase 1 — Capa 0: Director de eclipse por voz (imprescindible)

### Dominio (Shared, con tests)
- `Services/Eclipse/Director/` (carpeta nueva):
  - `EclipseShootingPlan` / `EclipsePlanStep`: paso con `UtcTime`, `EventKind`, `Role`
    (`Announce`, `FilterOff`, `FilterOn`, `Shoot`, `Bracket`, `StartVideo`, `StopVideo`),
    `CameraId?`, `ExposureSetting?`, clave de texto y argumentos.
  - `CameraRig`: cámara del perfil (`UserCamera`) + óptica (`UserTelescope` u objetivo manual) + ISO
    + rol (telescopio / gran angular / vídeo).
  - `IEclipsePlanBuilder` → construye el plan a partir de contactos + rigs, usando
    `IEclipseExposureCalculatorService` (no duplicar fórmulas). Avisos previos T-60 s, T-10 s y cuenta
    atrás 5…1 para C2/C3. En anular: **sin `FilterOff`** y sin bracket de totalidad.
  - `IEclipseDirector` → ejecuta el plan con `TimeProvider`: dispara cada paso por hora absoluta UTC
    (no por ticks acumulados), tolera jitter, y si un paso se ha perdido más de N s lo anuncia como
    perdido y continúa (no lo ejecuta tarde). Expone `StepStarted`, `StepFailed`.
- Tests: plan para total y anular; orden y offsets de avisos; paso perdido; cambio de ubicación; DST/zonas.

### Plataforma
- `IKeepAwakeService`: Android → *foreground service* (tipo `mediaPlayback`/`connectedDevice`) +
  `WakeLock` + pantalla encendida; Windows → `SetThreadExecutionState`; Web → Screen Wake Lock API (best effort).
- `ITimeSyncService`: desfase del reloj del dispositivo frente a NTP/HTTP `Date` y, en Android,
  hora GPS. El director aplica la corrección y la UI avisa si |desfase| > 1 s.
- TTS precalentado y comprobación de volumen/silencio antes de empezar.

### UI
- Página nueva **"Modo eclipse"** (p. ej. `/calculadoras/eclipse-solar/director`, enlazada desde la
  calculadora de tiempos; no tocar el menú lateral): pantalla completa, texto grande, modo rojo
  nocturno, próximo paso y cuenta atrás, tarjeta de ajustes por cámara, botón de parada.
- **Ensayo**: ejecutar el plan con "ahora simulado" = C2 − 3 min, a velocidad real y acelerada.
- Hoja imprimible por cámara (tabla hora → acción → ajustes).

**Aceptación:** ensayo completo en Android con pantalla bloqueada 15 min sin perder avisos; desfase
horario visible; plan correcto para 2027-08-02 y 2028-01-26 en la ubicación elegida; tests en verde.

---

## Fase 2 — Capa 1: disparo Bluetooth LE para la R6 Mark II

### 2a. Spike (antes de diseñar nada más) — requiere a Esteban con la cámara
- Página oculta de pruebas en MAUI Android: escanear, emparejar como mando BR-E1, disparar, mantener
  pulsado (ráfaga/AEB). Leer el protocolo en <https://github.com/iebyt/cbremote> (UUIDs, secuencia de
  emparejamiento); **no inventar UUIDs**.
- Documentar pasos de emparejamiento en la cámara (menú "Mando a distancia") y latencias medidas.
- Si el spike falla → saltar a Fase 3 y dejar la Fase 2 aparcada.

### 2b. Implementación
- `Shared`: `IShutterTrigger` (`State`, `PairAsync`, `ConnectAsync`, `TriggerAsync(TriggerKind, holdMs)`,
  `LastErrorKey`, evento de estado). `Web`/`Ssr`: implementación "no disponible".
- `ObservApp/Platforms/Android/CanonBleShutterTrigger.cs` (Windows con WinRT BLE como posible ampliación).
- Permisos Android 12+: `BLUETOOTH_SCAN`, `BLUETOOTH_CONNECT`; servicio en primer plano `connectedDevice`.
- Reconexión automática y estado visible; cada fallo se anuncia por voz ("Disparo fallido: dispara a mano").
- Integración en el director: pasos `Shoot`/`Bracket` asignados a la R6 II llaman al trigger; para
  AEB, la cámara en ráfaga + AEB y el trigger mantiene pulsado lo necesario.
- En ensayo, el disparo real exige confirmación explícita ("Disparos reales en ensayo: sí/no").

**Aceptación:** 50 disparos seguidos sin fallo en ensayo; reconexión tras apagar/encender la cámara;
el director sigue anunciando si se desconecta el Bluetooth.

---

## Fase 3 — Capa 2: portátil con eclipseClick (+ respaldo digiCamControl)
1. Investigar el formato de guion de eclipseClick y si importa ficheros; si no, generar la tabla
   exacta para introducirla en su asistente.
2. `IEclipsePlanExporter` (Shared, con tests): exporta el plan por cámara (CSV/texto/formato eclipseClick).
3. Verificar en eclipseClick (versión gratuita) que controla R6 II y 6D por USB y si admite ambas a la vez.
4. Solo si eclipseClick no cubre la 6D o las dos cámaras: cliente opcional del servidor web de
   digiCamControl (`localhost:5513`, comandos `slc=set` / `slc=capture`) en Windows.
5. ASI120MC: sin automatizar; el director anuncia "empieza a grabar vídeo" (FireCapture/SharpCap).

**Aceptación:** ensayo en el portátil con ambas Canon disparando según el plan importado/introducido.

---

## Fase 4 — Opcionales
- **CCAPI para la R6 II** (control completo por WiFi desde el móvil): registro gratuito en Canon,
  activación, cliente HTTP en Shared + enlace de red WiFi sin internet en Android (`bindProcessToNetwork`).
- **Cámara del móvil (Camera2)**: comprobar capacidad `MANUAL_SENSOR`, ráfagas con horquillado en
  cada evento; útil como gran angular.

---

## Fase 5 — Ensayos con el equipo real
- Ensayo en casa con simulación y todas las cámaras (disparos reales).
- Ensayo de campo con Sol real y filtros a la misma hora solar que el eclipse, unas semanas antes.
- Ensayo general con la checklist de [05](05_DIA_DEL_ECLIPSE.md) días antes del viaje.

## Riesgos principales
| Riesgo | Mitigación |
|---|---|
| El sistema suspende la app con pantalla bloqueada | Servicio en primer plano + wake lock + ensayo de 15 min bloqueado |
| Reloj del móvil desviado | `ITimeSyncService` (NTP/GPS) y corrección aplicada |
| Emparejamiento BLE inestable | Spike temprano; voz siempre activa; disparo manual como plan B |
| eclipseClick no cubre 6D/2 cámaras | digiCamControl como respaldo o 6D manual |
| Sin cobertura en el lugar | Todo cálculo offline; sincronizar hora antes de salir y usar GPS |
| Batería | Powerbank para móvil; alimentación USB-PD para la R6 II; baterías de repuesto |
