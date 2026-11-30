-- Verificación idempotente del bootstrap completo de esquema para instalaciones nuevas.
-- Este script no crea tablas nuevas: valida que las migraciones previas dejaron
-- listo el esquema mínimo esperado por ObservApp.

DO $$
BEGIN
  IF to_regclass('public.observation_sessions') IS NULL THEN
	RAISE EXCEPTION 'Missing table: public.observation_sessions';
  END IF;

  IF to_regclass('public.favorite_locations') IS NULL THEN
	RAISE EXCEPTION 'Missing table: public.favorite_locations';
  END IF;

  IF to_regclass('public.location_entries') IS NULL THEN
	RAISE EXCEPTION 'Missing table: public.location_entries';
  END IF;
END $$;

DO $$
BEGIN
  IF NOT EXISTS (
	SELECT 1
	FROM information_schema.columns
	WHERE table_schema = 'public'
	  AND table_name = 'location_entries'
	  AND column_name = 'date_local'
  ) THEN
	RAISE EXCEPTION 'Missing column: public.location_entries.date_local';
  END IF;

  IF NOT EXISTS (
	SELECT 1
	FROM information_schema.columns
	WHERE table_schema = 'public'
	  AND table_name = 'location_entries'
	  AND column_name = 'source'
  ) THEN
	RAISE EXCEPTION 'Missing column: public.location_entries.source';
  END IF;
END $$;

NOTIFY pgrst, 'reload schema';
