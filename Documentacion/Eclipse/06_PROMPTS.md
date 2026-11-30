# 06 — Prompts para retomar el trabajo

Prompts pensados para pegarlos tal cual en una sesión nueva con un agente de IA (Claude Code u otro)
abierta en la raíz del repositorio. Están escritos para que el agente tenga el contexto mínimo
necesario, sepa qué **no** debe hacer y entregue algo verificable.

Recomendación: **una fase por sesión**, en este orden. Antes de cada una, rellenar los huecos
marcados con `«…»`.

---

## Prompt común (pegar al principio de cualquier fase)

```
Vamos a trabajar en la automatización de fotografía de eclipses de ObservApp.
Lee primero, en este orden:
  1. CLAUDE.md
  2. Documentacion/Eclipse/README.md y los documentos 01 a 05 de esa carpeta
Son decisiones ya tomadas: no las reabras salvo que encuentres un problema real, y si lo encuentras,
explícamelo antes de cambiar de enfoque.

Reglas:
- ObservApp es el "director" del eclipse, no el driver de la cámara.
- La voz siempre debe sonar aunque falle cualquier automatización; ningún automatismo gestiona filtros.
- Lógica en servicios de ObservApp.Shared con tests (TimeProvider inyectado para todo lo temporal).
- Textos localizados en los 8 .resx a la vez; nada de texto literal en Razor ni en LastError.
- Verifica en el código real que existen los servicios/rutas que vas a usar; no inventes APIs,
  UUIDs Bluetooth ni formatos de fichero: si no puedes confirmarlos, dímelo.
- Ejecuta `dotnet test --project ObservApp.Shared.Tests/ObservApp.Shared.Tests.csproj` y compila los
  hosts afectados antes de darme el trabajo por terminado.
- No hagas commit ni push sin que te lo pida.

Mi equipo: Canon EOS R6 Mark II, Canon EOS 6D, ZWO ASI120MC «MC o MC-S», Celestron Evolution 8,
Sky-Watcher Classic 250P, móvil Android «modelo y versión de Android», portátil Windows «sí/no».
Ubicación prevista para el eclipse del 2027-08-02: «lugar o coordenadas».
Montaje elegido (03_EQUIPO_Y_OPTICA.md): «A / B / C», reductor 0,63× «sí/no», objetivos «…».
```

---

## Fase 0 — Preparación

```
Fase 0 del plan (04_PLAN_IMPLEMENTACION.md):
1. Añade al catálogo de equipo (ObservApp.Shared/Resources/equipment-catalog.json) la Canon EOS R6
   Mark II, el Celestron Evolution 8, el Sky-Watcher Skyliner 250P Classic y la ZWO ASI120MC, con
   datos de las fichas oficiales (busca y cita la fuente de cada dato). Mantén los tests en verde.
2. Revisa la lista "Datos a verificar" de 03_EQUIPO_Y_OPTICA.md buscando en fuentes oficiales
   (Canon, ZWO, eclipseClick) y actualiza el documento marcando cada punto como confirmado o no,
   con su enlace.
3. Con IEclipseCalculatorService, calcula los contactos del 2027-08-02 y del 2028-01-26 para mi
   ubicación y añádelos a 05_DIA_DEL_ECLIPSE.md.
Entrégame un resumen de lo que ha cambiado respecto a lo que suponíamos.
```

---

## Fase 1 — Director por voz (Capa 0)

```
Fase 1 del plan: el "Modo eclipse" (director por voz). Antes de escribir código:
- Lee CalculadoraTiemposEclipse.razor, IEclipseCalculatorService, IEclipseExposureCalculatorService,
  IEclipseAudioService e IEquipmentService, y dime qué reutilizas y qué falta.
- Propón la API de IEclipsePlanBuilder, IEclipseDirector, IKeepAwakeService e ITimeSyncService
  (firmas y modelos) y espera mi OK.

Después implementa en este orden, con tests en cada paso:
1. Modelos y IEclipsePlanBuilder (total y anular; avisos T-60, T-10 y cuenta atrás 5..1 en C2/C3;
   en anular sin quitar filtros ni bracket de totalidad).
2. IEclipseDirector con TimeProvider: pasos por hora UTC absoluta, tolerante a jitter; un paso
   perdido se anuncia como perdido y no se ejecuta tarde.
3. IKeepAwakeService (Android: servicio en primer plano + wake lock; Windows: SetThreadExecutionState;
   Web: Screen Wake Lock) e ITimeSyncService (NTP/HTTP Date; GPS en Android).
4. Página "Modo eclipse" enlazada desde la calculadora de tiempos (no tocar el menú lateral):
   pantalla completa, modo rojo, próximo paso, ajustes por cámara, ensayo a velocidad real y acelerada,
   hoja imprimible por cámara.
Criterio de aceptación: el que figura en 04_PLAN_IMPLEMENTACION.md. Dime exactamente qué tengo que
probar yo en el móvil (pantalla bloqueada 15 min) y cómo.
```

---

## Fase 2a — Spike Bluetooth con la R6 Mark II

```
Fase 2a: prueba de concepto de disparo por Bluetooth LE desde Android a mi Canon EOS R6 Mark II,
emulando el mando BR-E1.
- Estudia el protocolo en https://github.com/iebyt/cbremote (y otras fuentes que encuentres);
  resúmeme UUIDs, secuencia de emparejamiento y comandos de disparo/ráfaga citando el código fuente.
  No inventes valores.
- Crea una página oculta de pruebas solo para MAUI Android (no enlazada en el menú) que permita:
  escanear, emparejar, disparar una vez y mantener pulsado N ms. Muestra un log en pantalla.
- Añade los permisos necesarios (Android 12+) y explícame los pasos que debo hacer en la cámara.
- Mide y registra la latencia y documenta el resultado en Documentacion/Eclipse/
  (nuevo fichero 07_SPIKE_BLE.md), incluyendo si funciona o no y por qué.
Yo haré las pruebas con la cámara; prepárame una lista de pruebas concreta.
```

## Fase 2b — Integración Bluetooth

```
Fase 2b: el spike BLE funcionó (ver 07_SPIKE_BLE.md). Implementa IShutterTrigger en Shared
(con implementación "no disponible" para Web/SSR) y CanonBleShutterTrigger en Android, con
reconexión automática y estado visible. Intégralo en el director: los pasos Shoot/Bracket asignados
a la R6 II disparan por BLE; cada fallo se anuncia por voz sin detener el director; en ensayo, los
disparos reales requieren confirmación explícita. Criterio de aceptación: el de 04_PLAN_IMPLEMENTACION.md.
```

---

## Fase 3 — Portátil (eclipseClick / digiCamControl)

```
Fase 3: control de las dos Canon desde el portátil Windows con software gratuito.
1. Investiga (con fuentes) el formato de guion de eclipseClick, si importa ficheros, si su versión
   gratuita controla R6 Mark II y EOS 6D por USB y si admite dos cámaras a la vez.
2. Implementa IEclipsePlanExporter (Shared, con tests) que genere, por cámara, el formato que
   eclipseClick pueda importar o, si no es posible, una tabla exacta para introducir en su asistente.
3. Solo si eclipseClick no cubre la 6D o las dos cámaras: propón (sin implementar todavía) un cliente
   del servidor web de digiCamControl (localhost:5513) y espera mi OK.
Dime qué debo probar yo con las cámaras conectadas.
```

---

## Fase 4 — Opcionales

```
Fase 4 «CCAPI / cámara del móvil». Antes de implementar, evalúa con fuentes oficiales:
- CCAPI: compatibilidad de la R6 Mark II, proceso de registro/activación, endpoints para Tv, ISO,
  Av y disparo, y cómo mantener el tráfico por la WiFi de la cámara en Android.
- Camera2: cómo comprobar MANUAL_SENSOR desde MAUI y qué haría falta para ráfagas con horquillado.
Dame coste, riesgo y recomendación; no implementes hasta que elija.
```

---

## Consejos para sacar el máximo del agente
- Pide siempre **propuesta de API antes de implementar** en las fases 1 y 2b.
- Si una fase depende de hardware (BLE, USB), pide explícitamente **la lista de pruebas** que tienes que hacer tú.
- Al terminar cada fase, pide que actualice el estado en `Documentacion/Eclipse/README.md` y el changelog.
