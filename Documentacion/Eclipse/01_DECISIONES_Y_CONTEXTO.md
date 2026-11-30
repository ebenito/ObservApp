# 01 — Decisiones y contexto

## Objetivo original
Conectar un PC o un móvil Android a cámaras de fotos (réflex/mirrorless) y gestionar desde ObservApp
los disparos y su configuración (tiempo de exposición, apertura, ISO…), sobre todo para automatizar
la fotografía de eclipses solares.

## Requisitos acordados (orden de prioridad)
1. **Mínimo riesgo el día del eclipse.** Ante cualquier fallo técnico debe seguir habiendo una forma
   de hacer las fotos (nada crítico depende de un único dispositivo o protocolo).
2. **Sin hardware adicional**: móvil Android y/o portátil Windows con ObservApp, cámaras, cables y
   adaptadores normales. Se acepta **software adicional gratuito**.
3. Cámaras: réflex/mirrorless Canon y, en Android, la cámara del propio móvil.

## Alternativas evaluadas

| Opción | Veredicto | Motivo |
|---|---|---|
| gphoto2/PTP integrado en la app (rama `GPhoto2`) | ❌ Descartada | Riesgo y esfuerzo muy altos; ver [02](02_REVISION_RAMA_GPHOTO2.md) |
| PTP/IP genérico por WiFi | ❌ Descartada | Cada fabricante usa extensiones y emparejamiento propios; Canon exige operaciones EOS |
| USB-OTG móvil ↔ cámara (PTP directo o libgphoto2 con NDK) | ⏸️ Aplazada | Viable (EclipseDroid lo hace, de pago) pero mucho trabajo y casos raros |
| INDI / ASCOM Alpaca con equipo intermedio | ❌ Por requisito | Necesita Raspberry Pi o PC adicional |
| Eclipse Orchestrator | ❌ | De pago |
| Solar Eclipse Maestro, Umbra, CaptureEclipse | ❌ | Solo macOS |
| **Guía por voz + AEB en cámara** | ✅ Capa 0 | Cero dependencias técnicas; base de todo |
| **Mando BLE emulado desde el móvil** | ✅ Capa 1 | Sin hardware; protocolo mínimo (solo disparo). R6 II compatible con BR-E1 |
| **eclipseClick (gratuito, Windows, SDK oficiales Canon/Nikon/Sony)** | ✅ Capa 2 | Control completo de ajustes por USB sin drivers propios |
| digiCamControl (gratuito, open source, servidor web local :5513) | 🟡 Respaldo | Canon "experimental"; proyecto poco activo |
| Canon CCAPI (HTTP REST oficial por WiFi) | 🟡 Capa 3 | Control completo desde el móvil; requiere registro gratuito y WiFi estable |
| Cámara del móvil (Android Camera2) | 🟡 Capa 3 | Autónomo; calidad limitada; no todos los móviles tienen control manual |

## Decisiones
- **ObservApp es el director, no el driver.** Calcula contactos, anuncia por voz, indica ajustes y,
  cuando es posible, dispara por un canal simple (BLE). El control fino de la cámara lo hace software
  especializado con SDK oficiales.
- **La voz siempre suena**, aunque haya automatización activa. Si la automatización falla, el
  usuario sigue el guion a mano sin cambiar de modo.
- **Ningún automatismo gestiona los filtros solares**: la app solo avisa de quitarlos/ponerlos.
- **Ensayo obligatorio**: todo flujo debe poder ejecutarse en simulación con el equipo real
  (incluido disparo real por BLE en modo ensayo, con confirmación explícita).
- **Nada de binarios GPL dentro de la app** ni drivers que sustituyan los de Windows (Zadig/WinUSB).

## Fuentes consultadas (30-nov-2026)
- eclipseClick: <https://eclipseclick-website.pages.dev/> · precios: <https://eclipseclick-website.pages.dev/pricing>
- digiCamControl Single Command System: <https://digicamcontrol.com/doc/userguide/singlecmd> · CLI: <https://digicamcontrol.com/doc/userguide/cmd>
- Emulación BR-E1 en Android (referencia): <https://github.com/iebyt/cbremote>
- Mando BLE Sony (referencia de patrón): <https://f-droid.org/en/packages/org.staacks.alpharemote/>
- Multimarca BLE (ESP32, referencia de protocolos): <https://github.com/gkoh/furble>
- EclipseDroid (USB en Android, de pago): <https://play.google.com/store/apps/details?id=com.eclipsedroid>
- Lista de apps de la AAS: <https://eclipse.aas.org/resources/apps-software>
