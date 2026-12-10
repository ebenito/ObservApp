# Documentación de ObservApp

Índice de documentación técnica y guías del proyecto.

---

## 📚 Documentación Principal

### [Arquitectura/DocumentacionTecnica.md](Arquitectura/DocumentacionTecnica.md)
Documentación técnica completa del proyecto:
- Estructura de la solución
- Arquitectura general
- Refactorizaciones aplicadas
- Abstracciones de servicios
- Modelos de dominio
- Estado global reactivo
- Patrón MVVM
- Decisiones de diseño
- Trabajo pendiente (TODO)

---

### [Eclipse/](Eclipse/README.md)
Diseño (sin implementar) de la automatización de fotografía de eclipses: decisiones, revisión de la
rama `GPhoto2`, óptica del equipo, plan por fases, checklist del día y prompts para retomarlo.

---

## 🗒️ Changelog

Historial cronológico de cambios y nuevas funcionalidades:

- **[2026_12_calidad_accesibilidad_refactoring.md](changelog/2026_12_calidad_accesibilidad_refactoring.md)**  
  Calidad, accesibilidad por teclado y refactoring de componentes.

- **[2026_11_perfil_equipo.md](changelog/2026_11_perfil_equipo.md)**  
  Perfil de usuario, avatar y gestión de equipo astronómico.

- **[2026_10-release-1.4.0.md](changelog/2026_10-release-1.4.0.md)**  
  Release 1.4.0 y mejoras de entrega.

- **[Índice completo de changelog](changelog/INDEX.md)**

---

## 🛠️ Guías y Arquitectura

### [Guias/guia-solucion-web-no-abre.md](Guias/guia-solucion-web-no-abre.md)
Soluciones paso a paso para cuando la versión web no abre el navegador desde Visual Studio.

### [Guias/solucion-problemas-ubicaciones.md](Guias/solucion-problemas-ubicaciones.md)
Guía de incidencias y verificación para gestión de ubicaciones.

### [Arquitectura/arquitectura-web-depuracion.md](Arquitectura/arquitectura-web-depuracion.md)
Guía completa sobre arquitectura web de ObservApp y depuración.

### [Arquitectura/NAVEGACION_DINAMICA.md](Arquitectura/NAVEGACION_DINAMICA.md)
Implementación de navegación contextual y botón de volver dinámico.

---

## 📋 Planes de Implementación

### [Planes/implementation_plan.md](Planes/implementation_plan.md)
Plan detallado de la implementación del sistema de gestión de ubicaciones favoritas.

---

## 🚀 Scripts de Inicio

En la raíz del proyecto:

- **`start-web.ps1`** — Script PowerShell para iniciar la versión web
- **`start-web.bat`** — Script Batch para iniciar la versión web

Uso:
```powershell
# PowerShell
.\start-web.ps1

# CMD
start-web.bat
```

---

## 📁 Estructura de la Documentación

```
Documentacion/
├── README.md
├── Arquitectura/
├── Catalogos/
├── Guias/
├── Planes/
├── Claude/
├── changelog/
├── Eclipse/
└── Supabase/
```

---

## 🔗 Enlaces Útiles

- [Repositorio GitHub](https://github.com/ebenito/ObservApp)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Blazor WebAssembly](https://learn.microsoft.com/es-es/aspnet/core/blazor/hosting-models#blazor-webassembly)
- [.NET MAUI](https://learn.microsoft.com/es-es/dotnet/maui/)
- [Syncfusion Blazor Components](https://www.syncfusion.com/blazor-components)
- [Leaflet.js Documentation](https://leafletjs.com/)
- [CosineKitty.AstronomyEngine](https://github.com/cosinekitty/astronomy)

---

## 💡 Consejos para Nuevos Desarrolladores

1. **Empieza leyendo:**
   - `README.md` del proyecto raíz (visión general)
   - `Arquitectura/DocumentacionTecnica.md` (arquitectura detallada)
   - `Arquitectura/arquitectura-web-depuracion.md` (cómo depurar correctamente)

2. **Para ejecutar el proyecto:**
   - Versión web: `.\start-web.bat` o establecer `ObservApp.Web` como inicio en VS
   - Versión MAUI: Establecer `ObservApp` como proyecto de inicio en VS

3. **Para entender cambios recientes:**
   - Revisa el changelog más reciente en `changelog/`

4. **Si encuentras un problema:**
   - Consulta primero las guías de solución de problemas
   - Revisa los issues cerrados en GitHub
   - Verifica el changelog por si ya fue reportado/solucionado

---

## 📝 Convenciones de Documentación

- **Changelog:** Nombrado como `YYYY_MM-descripcion-breve.md`
- **Guías de solución:** Prefijo `guia-` o `solucion-`
- **Formato:** Markdown con tablas, listas y bloques de código
- **Idioma:** Español (documentación interna), código y comentarios en inglés cuando sea estándar

---

**Última actualización:** Diciembre 2026
