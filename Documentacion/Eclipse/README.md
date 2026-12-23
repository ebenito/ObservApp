# Automatización de fotografía de eclipses — documentación de diseño

> Estado: **diseño cerrado, sin implementar** (30-nov-2026).
> Objetivo prioritario: **que funcione el día del eclipse con el mínimo riesgo**, sin hardware
> adicional (solo móvil Android y/o portátil Windows con ObservApp + cámaras + software gratuito).

| Documento | Contenido |
|---|---|
| [01_DECISIONES_Y_CONTEXTO.md](01_DECISIONES_Y_CONTEXTO.md) | Objetivo, restricciones, alternativas evaluadas y decisiones tomadas |
| [02_REVISION_RAMA_GPHOTO2.md](02_REVISION_RAMA_GPHOTO2.md) | Revisión de la rama `GPhoto2` (por qué no se fusiona y qué se aprovecha) |
| [03_EQUIPO_Y_OPTICA.md](03_EQUIPO_Y_OPTICA.md) | Equipo de Esteban, cálculos ópticos, montajes candidatos y datos a verificar |
| [04_PLAN_IMPLEMENTACION.md](04_PLAN_IMPLEMENTACION.md) | Fases, tareas, ficheros, criterios de aceptación y tests |
| [05_DIA_DEL_ECLIPSE.md](05_DIA_DEL_ECLIPSE.md) | Montaje de campo, planes de respaldo y checklist |
| [06_PROMPTS.md](06_PROMPTS.md) | Prompts listos para retomar cada fase con un agente de IA |

## Resumen en 5 líneas

1. ObservApp **no hace de driver de cámara**: es el *director* (tiempos, voz, ajustes por fase).
2. **Capa 0** — guía por voz robusta (pantalla bloqueada, hora verificada, ensayo). Funciona con cualquier cámara.
3. **Capa 1** — disparo por **Bluetooth LE** desde el móvil a la **Canon R6 Mark II** (emulando el mando BR-E1) + horquillado (AEB) en cámara.
4. **Capa 2** — control completo desde el portátil con software gratuito que usa los SDK oficiales (**eclipseClick**); ObservApp exporta el plan.
5. **Capa 3** (opcional) — cámara del móvil (Camera2) y CCAPI de Canon por WiFi para la R6 II.

## Eclipses objetivo (catálogo de `EclipseCalculatorService`)

- **2027-08-02 — total** (pasa por el sur de España). Objetivo principal.
- **2028-01-26 — anular** (España/Portugal). ⚠️ En un anular **el filtro solar no se quita nunca**: no hay bracket de totalidad.

Confirmar trayectoria, contactos y duración para la ubicación elegida con la propia calculadora de la app.
