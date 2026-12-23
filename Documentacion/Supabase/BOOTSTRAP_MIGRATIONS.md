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
9. `20261223132000_observation_sessions_add_altitude_m.sql` — añade `altitude_m` a `observation_sessions` (prerrequisito para despliegues con la app que persiste altitud)

## Notas

- `20260818121711_init_observation_sessions.sql` se conserva por compatibilidad histórica, pero la referencia para bootstrap actual es `20260818150000_init_schema.sql`.
- La migración final de verificación falla explícitamente si falta alguna tabla/columna crítica, para detectar entornos incompletos temprano.
- Todas las migraciones son idempotentes (`IF NOT EXISTS` / `DROP POLICY IF EXISTS`) y compatibles con reprocesado controlado.
- Antes de publicar una versión de app que escriba altitud de sesión, debe estar aplicada `20261223132000_observation_sessions_add_altitude_m.sql`; de lo contrario, los guardados pueden fallar por columna inexistente.
