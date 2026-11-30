# Supabase bootstrap de migraciones (instalación limpia)

Orden esperado en una base vacía:

1. `20260818150000_init_schema.sql`
2. `20261105120000_init_favorite_locations.sql`
3. `20261123120000_init_location_entries.sql`
4. `20261123160000_location_entries_date_local.sql`
5. `20261124120000_location_entries_favorites.sql`
6. `20261130100000_bootstrap_schema_verification.sql`

## Notas

- `20260818121711_init_observation_sessions.sql` se conserva por compatibilidad histórica, pero la referencia para bootstrap actual es `20260818150000_init_schema.sql`.
- La migración final de verificación falla explícitamente si falta alguna tabla/columna crítica, para detectar entornos incompletos temprano.
- Todas las migraciones son idempotentes (`IF NOT EXISTS` / `DROP POLICY IF EXISTS`) y compatibles con reprocesado controlado.
