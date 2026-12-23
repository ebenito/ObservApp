# Índice de Cambios - Octubre 2024 a Enero 2025

## Última Actualización
**2026-12-23** - Planificación + previsión astronómica (fases 0–5, fixes de navegación y pendiente de parpadeo)

---

## 📚 Changelog del Proyecto

### 2026-12: Planificación + previsión astronómica (sesión)
**Archivo:** `2026_12_planificacion_prevision_astronomica.md`

- Implementación por fases 0–5 del plan de Planificación + Previsión
- Servicio meteo astronómico (Open-Meteo + 7Timer) con fallback y caché
- Búsqueda de ubicación por nombre, mapa y altitud automática
- Sugerencias de objetos visibles con checks y semántica observados/planificados
- Fixes de Home/Historial hacia edición directa de planificación
- Incidencia abierta documentada: parpadeo al cargar planificación existente

---

### 2026-12: Calidad, accesibilidad y refactoring
**Archivo:** `2026_12_calidad_accesibilidad_refactoring.md`

- Tests de arquitectura con NetArchTest + Mono.Cecil (reglas MAUI/HttpClient enforceadas)
- Accesibilidad por teclado (ClickableDiv) y clave localizada en 8 idiomas
- Skip explícito del test de integración Supabase en CI
- Efemerides.razor 1171→419 líneas; CalculadoraTiemposEclipse 1081→500 líneas
- Limpieza de código muerto (DsoList, .Backup.tmp)

---

### 2026-11: Perfil de usuario y equipo
**Archivo:** `2026_11_perfil_equipo.md`

- Perfil en Supabase (nick + avatar predefinido)
- Telescopios, oculares (n:m con telescopios) y cámaras del usuario
- Catálogo local de equipo (JSON embebido) con marca `is_manual`
- Tarjeta de perfil en la portada y selector "Mi equipo" en las calculadoras

---

### 2026-11: Sprint de calidad y endurecimiento
**Archivo:** `2026_11_sprint_calidad_endurecimiento.md`

Mejoras transversales de calidad:
- Seguridad de sesión (sin persistencia de contraseña)
- Hardening de autenticación Supabase
- CI con gates y cache
- Cobertura de tests ampliada
- Observabilidad y errores localizados

---

### 2025-01: Autenticación y Persistencia en Supabase
**Archivo:** `2025_01-autenticacion-supabase.md`

Implementación completa de:
- ✅ Sistema de autenticación con Supabase (SignIn, SignUp, SignOut)
- ✅ CRUD de sesiones de observación
- ✅ Row Level Security (RLS) en base de datos
- ✅ ViewModel MVVM con propiedades observables
- ✅ Stubs para SSR (no-op)
- ✅ Localización a 6 idiomas (18 claves nuevas)
- ✅ Configuración segura (appsettings.Local.json)

**Archivos creados:** 9
**Archivos modificados:** 15
**Estado:** ✅ Compilable y listo para usar

---

### 2026-06: Refactoring de Arquitectura Completa
**Archivo:** `2026_06-refactoring-arquitectura-completa.md`

Reorganización del proyecto en capas compartidas:
- Centralización de lógica en ObservApp.Shared (RCL)
- Patrón de interfaces compartidas
- Implementaciones específicas por plataforma

---

### 2026-05: Calculadora de Sol y Luna
**Archivo:** `2026_05-calculadora-sol-luna.md`

Nuevas calculadoras astronómicas:
- Cálculos de posición solar y lunar
- Integración con AstronomyEngine

---

### 2026-04: Arquitectura Base
**Archivo:** `2026_04-arquitectura-base.md`

Estructura inicial:
- Proyecto MAUI + Blazor compartido
- Estructura de carpetas
- Configuración de recursos

---

## 🔍 Cómo Navegar

### Por Funcionalidad

#### Autenticación y Bases de Datos
- Ver: `2025_01-autenticacion-supabase.md`
- Archivo técnico: `Documentacion/Supabase/Supabase_SQL_Schema.sql`
- Localización: `Documentacion/Supabase/Localization_Summary.md`

#### Arquitectura General
- Ver: `2026_06-refactoring-arquitectura-completa.md`
- Estructura de proyectos: `2026_04-arquitectura-base.md`

#### Calculadoras Astronómicas
- Ver: `2026_05-calculadora-sol-luna.md`

### Por Proyecto

#### 📱 ObservApp (MAUI)
- Plataformas: Android, Windows
- Características: Autenticación real, CRUD real
- Ver: `2025_01-autenticacion-supabase.md`

#### 🌐 ObservApp.Web.Client (Blazor WASM)
- Plataforma: Web (navegador)
- Características: Autenticación real, CRUD real
- Ver: `2025_01-autenticacion-supabase.md`

#### 🖥️ ObservApp.Web (ASP.NET Core SSR)
- Plataforma: Servidor
- Características: Renderizado en servidor, stubs de auth
- Ver: `2025_01-autenticacion-supabase.md`

#### 📦 ObservApp.Shared (Razor Class Library)
- Contenido: Interfaces, ViewModels, Modelos
- Características: Agnóstico a plataforma
- Ver: Todos los changelog

---

## 📋 Estado Actual (2025-01)

| Componente | Estado | Documentación |
|------------|--------|-----------------|
| Autenticación | ✅ Implementado | `2025_01-autenticacion-supabase.md` |
| CRUD Observaciones | ✅ Implementado | `2025_01-autenticacion-supabase.md` |
| Base de Datos | ✅ Schema completo | `Supabase_SQL_Schema.sql` |
| Localización | ✅ 6 idiomas, 18 claves | `Localization_Summary.md` |
| MVVM ViewModel | ✅ Completo | `2025_01-autenticacion-supabase.md` |
| AppState | ✅ Actualizado | `2025_01-autenticacion-supabase.md` |
| Compilación | ✅ Exitosa | - |

---

## 🚀 Integración Recomendada

Si eres nuevo en el proyecto, sigue este orden:

1. **Lee arquitectura general**
   - `2026_06-refactoring-arquitectura-completa.md`
   - `2026_04-arquitectura-base.md`

2. **Entiende la autenticación**
   - `2025_01-autenticacion-supabase.md` (Secciones 1-3)

3. **Configura credenciales**
   - `2025_01-autenticacion-supabase.md` (Sección "Configuración")
   - `2025_01-autenticacion-supabase.md` (Sección "Guía de Instalación")

4. **Revisa las claves i18n**
   - `Localization_Summary.md`

5. **Implementa UI según tu plataforma**
   - MAUI: Crea LoginPage.xaml
   - Blazor: Crea componente Login.razor

6. **Prueba localmente**
   - Con appsettings.Local.json configurado

---

## 📝 Cómo Documentar Nuevos Cambios

Al agregar nuevas funcionalidades:

1. Crea archivo: `Documentacion/changelog/YYYY_MM-descripcion.md`
2. Usa esta estructura:
   ```
   # YYYY-MM - Descripción del Cambio

   **Fecha:** 
   **Versión:**
   **Alcance:**
   **Estado:**

   ## Tabla de Contenidos
   ## Objetivo
   ## Cambios Implementados
   ## Archivos Creados/Modificados
   ## Próximos Pasos
   ```

3. Actualiza este INDEX.md

---

## 🔗 Enlaces Rápidos

- **Supabase Docs**: https://supabase.com/docs
- **MAUI Docs**: https://learn.microsoft.com/en-us/dotnet/maui/
- **Blazor Docs**: https://learn.microsoft.com/en-us/aspnet/core/blazor/
- **Community Toolkit**: https://github.com/CommunityToolkit/dotnet
- **GitHub Proyecto**: https://github.com/ebenito/ObservApp

---

## 📊 Estadísticas del Proyecto (2025-01)

| Métrica | Valor |
|---------|-------|
| Archivos de changelog | 5 |
| Documentación técnica | 3+ |
| Proyectos principales | 4 |
| Idiomas soportados | 6 |
| Claves i18n agregadas | 18 |
| Servicios de autenticación | 3 |
| Líneas de código nuevo | ~1000+ |

---

**Última actualización:** 2025-01-15  
**Próxima revisión sugerida:** Después de implementar UI de login
