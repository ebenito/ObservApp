# Supabase bootstrap de migraciones (instalación limpia)

Orden esperado en una base vacía:

1. `20260818150000_init_schema.sql`
2. `20261105120000_init_favorite_locations.sql`
3. `20261123120000_init_location_entries.sql`
4. `20261123160000_location_entries_date_local.sql`
5. `20261124120000_location_entries_favorites.sql`
6. `20261130100000_bootstrap_schema_verification.sql`
7. `20261130120000_init_profile_equipment.sql` — perfil (`profiles`) y equipo (`user_telescopes`, `user_eyepieces`, `user_cameras`, `user_telescope_eyepieces`) + función `is_nick_available`
8. `20261130130000_profile_equipment_grants.sql` — `GRANT` a `authenticated` sobre esas tablas (el proyecto no concede permisos automáticos a tablas nuevas; sin ellos la API devuelve 42501)
9. `20261223132000_observation_sessions_add_altitude_m.sql` — añade `altitude_m` a `observation_sessions`.
10. `20261223145000_observation_sessions_schema_alignment.sql` — migración requerida antes de publicar la app actual; normaliza `targets` a JSONB, conserva/añade `altitude_m`, recompone RLS, trigger, permisos y recarga PostgREST.
11. `20261223150000_observation_sessions_schema_verification.sql` — comprueba columnas, JSONB y permisos y falla explícitamente si la migración anterior no quedó aplicada.
12. `20261223153000_complete_schema_verification.sql` — verificación integral del contrato de BD usado por ObservApp: tablas principales, tipos de `observation_sessions`, PK/FK, RLS, políticas, permisos, trigger y prueba opcional de payload real.

## Notas

- `20260818121711_init_observation_sessions.sql` se conserva por compatibilidad histórica, pero la referencia para bootstrap actual es `20260818150000_init_schema.sql`.
- Las migraciones de verificación `20261130100000...` y `20261223150000...` fallan explícitamente si falta alguna tabla/columna/permiso crítico, para detectar entornos incompletos temprano.
- Todas las migraciones son idempotentes (`IF NOT EXISTS` / `DROP POLICY IF EXISTS`) y compatibles con reprocesado controlado.
- Antes de publicar o probar una versión de app que guarda sesiones, debe estar aplicada `20261223145000_observation_sessions_schema_alignment.sql`. Esta migración incluye la altitud y alinea `targets`, RLS, permisos, trigger y caché de PostgREST. La migración anterior de altitud puede seguir aplicándose por compatibilidad.
- Error típico si falta la alineación: `No se pudo completar la operación de observaciones`, causado normalmente por `PGRST204`/columna no encontrada, `42501`/permisos o payload incompatible con el tipo de `targets`.
