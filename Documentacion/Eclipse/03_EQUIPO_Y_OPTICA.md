# 03 — Equipo y óptica

## Equipo de Esteban

| Equipo | Datos | Notas para el eclipse |
|---|---|---|
| **Celestron Evolution 8** | SCT 203 mm, F 2032 mm, f/10 · montura alt-az GoTo con seguimiento, WiFi y batería integrados | **Plataforma fotográfica principal** (seguimiento) |
| **Sky-Watcher Classic 250P** | Dobson 254 mm, F 1200 mm, f/4,7 · **sin seguimiento** | No apto para foto automatizada (el Sol deriva); uso visual con filtro de apertura completa |
| **Canon EOS R6 Mark II** | Full frame 35,9 × 23,9 mm, 6000 × 4000 px (≈ 5,98 µm) | Cámara principal. Bluetooth (BR-E1), WiFi (CCAPI), USB-C (EDSDK) |
| **Canon EOS 6D** (2012) | Full frame 35,8 × 23,9 mm, 5472 × 3648 px (6,55 µm) | **Sin Bluetooth.** WiFi antiguo (no CCAPI). USB 2.0 (EDSDK) |
| **ZWO ASI120MC** | 1280 × 960 px, 3,75 µm → 4,8 × 3,6 mm | Vídeo de alta resolución del limbo (perlas de Baily, protuberancias). Confirmar si es MC (USB2) o MC-S (USB3) |
| Móvil Android | — | Director (voz/tiempos), mando BLE, cámara opcional |
| Portátil Windows (quizá) | — | eclipseClick (Canon por USB) + FireCapture/SharpCap (ASI120) |

## Tamaño del Sol en el sensor

Diámetro aparente del Sol a primeros de agosto (Tierra cerca del afelio): **≈ 31,5′ = 0,525°**
(0,009163 rad). Diámetro de la imagen: `d = F × 0,009163`.

| Configuración | Focal | f/ | Sol en sensor | Campo R6 II (FF) | Escala R6 II |
|---|---|---|---|---|---|
| Evolution 8 a foco primario | 2032 mm | 10 | 18,6 mm | 1,01° × 0,67° | 0,61″/px |
| Evolution 8 + reductor 0,63× | ≈ 1280 mm | 6,3 | 11,7 mm | 1,61° × 1,07° | 0,96″/px |
| 250P a foco primario | 1200 mm | 4,7 | 11,0 mm | 1,71° × 1,14° | 1,03″/px |

**Focal máxima para que quepa la corona** en el lado corto de un full frame (23,9 mm), expresada en
diámetros solares visibles (`F = 23,9 / (N × 0,009163)`):

| N diámetros | Equivale a corona hasta | Focal máxima |
|---|---|---|
| 1 | solo el disco | 2608 mm |
| 2 | 2 R☉ desde el centro | 1304 mm |
| 3 | 3 R☉ | 869 mm |
| 4 | 4 R☉ | 652 mm |

Conclusión: **Evolution 8 + reductor 0,63×** encuadra disco + corona interior (~2 R☉). La corona
exterior (3–4 R☉) pide 600–850 mm (teleobjetivo) o la 6D con otro objetivo.

**ASI120MC** (4,8 × 3,6 mm): a 2032 mm cubre 8,1′ × 6,1′ (0,38″/px); a 1280 mm, 12,9′ × 9,7′.
El Sol mide ~31,5′ → ve **un tramo del limbo**: ideal para C2/C3 apuntando al punto de contacto.

## Deriva sin seguimiento (250P)
El Sol se desplaza ≈ 15″/s ≈ 0,25°/min. A 1200 mm con la R6 II centrada, el borde del Sol toca el
marco en ~1–2 min; con la ASI120 (10′ de campo) en segundos. **Descartado para foto automatizada.**

## Montajes candidatos (decisión pendiente)

| Opción | Evolution 8 | 6D | ASI120MC | Comentario |
|---|---|---|---|---|
| **A (recomendada)** | R6 II + reductor 0,63× | Teleobjetivo o gran angular en trípode | Opcional (solo si se puede acoplar con seguimiento) | Equilibrio corona/detalle; R6 II controlable por BLE |
| B | R6 II a 2032 mm | Teleobjetivo/paisaje | — | Más detalle de protuberancias, corona recortada |
| C | ASI120MC a foco primario (vídeo de limbo) | R6 II con teleobjetivo en trípode | — | La R6 II sin seguimiento: exposiciones cortas y reencuadre |

## Datos a verificar antes de implementar (no confirmados)
- R6 Mark II: compatibilidad BR-E1 por Bluetooth; nº de tomas y rango del AEB (¿hasta 7 y ±3 EV?);
  intervalómetro interno; compatibilidad CCAPI (lista oficial de Canon); soporte en la versión
  actual de EDSDK; obturador electrónico de primera cortinilla para evitar vibración.
- EOS 6D: nº de tomas AEB configurable; intervalómetro interno; soporte en EDSDK actual
  (y en eclipseClick); puerto de disparo N3.
- eclipseClick: si controla **dos cámaras a la vez**; formato del guion y si se puede importar.
- Si existe reductor 0,63× y los adaptadores T2/EF/RF necesarios; filtros solares de apertura
  completa para el Evolution 8 y para los objetivos.
- Objetivos disponibles (teleobjetivo 300–600 mm) y trípode/montura.

## Cambios necesarios en el catálogo de equipo (`Resources/equipment-catalog.json`)
- Añadir **Canon EOS R6 Mark II** (6000 × 4000, ≈ 5,98 µm), **Celestron Evolution 8** (203/2032, `sct`),
  **Sky-Watcher Skyliner 250P Classic** (254/1200, `dobsonian`) y **ZWO ASI120MC** (USB2; ya está la MC-S).
- Mientras no haya modelo de accesorios (reductores/barlows), el usuario puede guardar
  "Evolution 8 + reductor 0,63×" como telescopio manual 203/1280.
