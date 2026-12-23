# 2026-11 — Perfil de usuario y equipo astronómico

## Objetivo
Personalizar la app con un perfil (nick y avatar) y guardar el equipo del usuario
(telescopios, oculares y cámaras) para mostrarlo en la portada y rellenar las calculadoras.

---

## Supabase
Migración `supabase/migrations/20261130120000_init_profile_equipment.sql` (idempotente):

| Tabla | Contenido |
|---|---|
| `profiles` | `user_id` (PK), `email`, `nick` (único sin distinguir mayúsculas, 3–24), `avatar_id` |
| `user_telescopes` | marca, modelo, tipo óptico, apertura, focal, `is_default`, `is_manual`, `catalog_id` |
| `user_eyepieces` | focal, AFOV, diafragma de campo y barril opcionales, `is_manual`, `catalog_id` |
| `user_cameras` | tamaño de píxel, resolución, color/mono, `is_manual`, `catalog_id` |
| `user_telescope_eyepieces` | n:m: qué oculares usa el usuario con cada telescopio |

- RLS en todas: cada usuario solo ve y modifica sus filas. Los enlaces n:m además exigen que
  telescopio y ocular sean del usuario.
- Función `is_nick_available(p_nick)` (`SECURITY DEFINER`) para comprobar el nick sin exponer perfiles ajenos.
- Los equipos guardan **copia** de sus datos ópticos: `catalog_id` es solo referencia.
  `is_manual = true` si no viene del catálogo o si el usuario cambió sus datos ópticos.
- Al guardar el perfil, el nick se copia en `user_metadata.display_name` (menú lateral y saludo).

## Catálogo local
`ObservApp.Shared/Resources/equipment-catalog.json` (recurso embebido, mismo patrón que `dso-catalog.json`):
55 telescopios, 92 oculares y 44 cámaras con datos de fabricante. Se regenera/amplía editando el JSON;
los `id` (slug marca-modelo) no deben cambiar una vez publicados.

## Avatares
12 SVG en `ObservApp.Shared/wwwroot/avatars/` (< 1 KB cada uno). El id (`saturn`, `moon`, …) es lo que
se guarda en `profiles.avatar_id`; la lista está en `AvatarCatalog`. Si en el futuro se usan fotos,
WebP es el formato adecuado; basta con cambiar `FileName` manteniendo el id.

## Código
- Modelos: `Models/Equipo/` (`UserProfile`, `UserTelescope`, `UserEyepiece`, `UserCamera`,
  `UserTelescopeEyepiece`, `EquipmentCatalog`, `AvatarCatalog`).
- Servicios: `Services/Equipo/` — `IProfileService`/`SupabaseProfileService`,
  `IEquipmentService`/`SupabaseEquipmentService` (caché en memoria por usuario),
  `IEquipmentCatalogProvider`, `EquipmentFactory`, `EquipmentValidator`, `EquipmentOptics`,
  `UserEquipmentSet`. Stubs `SsrProfileService` y `SsrEquipmentService` en `ObservApp.Web`.
- UI:
  - Página `/perfil` (`Pages/Perfil/`, privada con `AuthGuard`, ámbito CSS compartido `b-perfil-shared`).
  - `HomeProfileCard`: ocupa el hueco del primer bloque de la portada (avatar, nick, telescopio
    principal y aumentos con cada ocular).
  - `MyEquipmentPicker`: selector "Mi equipo" en Aumentos, FOV, Resolución, Escala de placa y
    Exposición de eclipse. Aplica el telescopio principal y la primera cámara al abrir.
  - Menú lateral: el nombre del usuario enlaza a `/perfil`.
- i18n: claves `Profile_*`, `Equipment_*`, `Avatar_*`, `Nav_Profile` en los 8 idiomas.
- Tests: `ObservApp.Shared.Tests/Services/Equipo/` (catálogo, validación, óptica, conjunto de equipo, avatares).
