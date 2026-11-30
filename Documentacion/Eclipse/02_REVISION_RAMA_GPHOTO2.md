# 02 — Revisión de la rama `GPhoto2` (30-nov-2026)

**Veredicto: no fusionar.** Divergió de `develop` en junio de 2026 (merge-base `9cc63c9`) y está
**186 commits por detrás**. Se conserva como referencia; lo aprovechable es el concepto de
`ICameraService` + `CameraManager` (orquestación cancelable por evento).

## Contenido de la rama
- `ObservApp.Shared/Interfaces/ICameraService.cs`, `Models/ExposureSetting.cs`,
  `Services/CameraManager.cs`, `Services/MockCameraService.cs`, `Services/EclipseExposureCalculator.cs`,
  `State/EclipseCameraProfileState.cs`.
- Windows: `Platforms/Windows/GPhoto2CameraService.cs` (lanza `gphoto2.exe` por comando) +
  `Tools/gphoto2/` (≈60 binarios MSYS2) + `Tools/Pack-GPhoto2.ps1`.
- Android: `Platforms/Android/PtpIpCameraService.cs` (PTP/IP por WiFi, sin gphoto2).
- UI de disparo automático en `CalculadoraTiemposEclipse.razor`.

## Bugs que impedirían disparar correctamente
### Windows (`GPhoto2CameraService`)
- Velocidades ≥ 1 s se generan como `2"` y se pasan sin escapar → comilla desbalanceada, el comando falla.
- Al cancelar o agotar el timeout no se mata el proceso (`WaitForExitAsync(ct)`): `gphoto2.exe`
  sigue reteniendo el USB y los comandos siguientes fallan ("Could not claim USB device").
- El timeout de 10 s de `SetExposureAsync` lanza `OperationCanceledException`, que `CameraManager`
  interpreta como "cancelado por nuevo evento": la serie se aborta en silencio.
- `--trigger-capture` no espera fin de exposición → el siguiente `--set-config-value` llega con la
  cámara ocupada (bracket de corona con exposiciones de 2–4 s).
- Un proceso y una sesión PTP completa por comando (1–3 s cada uno, 2 por foto).
- Claves y valores dependen del fabricante (`aperture` vs `f-number`, `2` vs `2.0000s`); no se leen
  las opciones con `--get-config`.
- `IsConnected` nunca vuelve a `false` si se desenchufa la cámara.

### Android (`PtpIpCameraService`)
- `FNumber` y `ExposureIndex` son UINT16 en PTP; se envían 4 bytes → la cámara los rechaza.
  (El comentario de `ExposureTime` dice "décimas de segundo"; el código usa 0,1 ms, que es correcto.)
- No se lee el canal de eventos ni se responde a *Probe Request* (Canon corta la conexión).
- Cancelar a mitad de transacción desincroniza el protocolo.
- `ConnectAsync` no es idempotente y fuga sockets en reconexión o fallo de handshake.
- `OpenSession` debería usar `TransactionID = 0`.
- Android no enruta por una WiFi sin internet: falta `bindProcessToNetwork`/`WifiNetworkSpecifier`.
- En la práctica Canon necesita emparejamiento y operaciones EOS propietarias: el enfoque
  "agnóstico" no funciona con las cámaras de Esteban.

### Orquestación y UI
- Errores de ajuste/disparo solo van a `LastError`; `CameraManager` sigue disparando y cuenta fotos fallidas.
- Si `ConnectAsync` devuelve `false`, la secuencia continúa.
- En simulación dispara la **cámara real** si está conectada, aunque no se haya activado el automático.
- Ventana de disparo de 2 s sin recuperación; en Android, con pantalla bloqueada, se pierden eventos.
- En Web se registra `MockCameraService`: muestra "Conectada" y disparos falsos.

## Desfase con `develop` e incumplimiento de convenciones
- Rutas antiguas (`Pages/CalculadoraEclipse.razor`, `Services/EclipseCalculatorService.cs`);
  `EclipseExposureCalculator` duplica `Services/Calculadoras/ExposicionEclipse/EclipseExposureCalculatorService`.
- Syncfusion 34.1.30 (develop usa 35.x); `Package.appxmanifest` con `Version="1.1.4.0"` (debe ser
  `0.0.0.0`); `GenerateTemporaryStoreCertificate`; `package=` en `AndroidManifest.xml`.
- Textos en español hardcodeados y `LastError` literales; `.resx` tocados en 6 de 8 idiomas;
  estilos inline; carpeta `Interfaces/` ajena a `Services/<Área>/`; sin tests.

## Binarios y licencias
- ~7 MB de binarios en git, incluidos 30 `.dll.a` inútiles en ejecución.
- `gphoto2.exe` y `libreadline` son GPL, `libgphoto2` LGPL: distribuirlos en el MSIX exige textos de
  licencia y oferta de código fuente (no incluidos). Solo x64.
- En Windows, gphoto2 requiere sustituir el driver de la cámara por WinUSB (Zadig); la app no lo explica.
- `Pack-GPhoto2.ps1` con rutas absolutas del equipo de desarrollo.

## Qué reutilizar al rehacer
- La idea de **cancelar automáticamente la serie anterior al llegar un nuevo evento** (`CameraManager`).
- `ExposureSetting.ShutterSeconds` (con tests) como parser de velocidades.
- La UX de "probar disparo para este evento" desde la lista de contactos.
