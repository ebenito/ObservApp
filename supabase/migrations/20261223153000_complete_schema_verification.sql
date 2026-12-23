-- Verificación completa del esquema necesario por ObservApp.
-- Esta migración no modifica datos ni estructuras: comprueba el contrato de base de datos
-- que usa la aplicación y devuelve un diagnóstico explícito si falta algún elemento.

DO $observapp_schema$
DECLARE
  missing_text text := '';
  table_name text;
BEGIN
  -- Tablas principales usadas por la aplicación.
  FOR table_name IN
	SELECT name
	FROM (VALUES
	  ('observation_sessions'),
	  ('favorite_locations'),
	  ('location_entries'),
	  ('profiles'),
	  ('user_telescopes'),
	  ('user_eyepieces'),
	  ('user_cameras'),
	  ('user_telescope_eyepieces')
	) AS required_tables(name)
  LOOP
	IF to_regclass(format('public.%I', table_name)) IS NULL THEN
	  missing_text := missing_text || format(', missing table public.%I', table_name);
	END IF;
  END LOOP;

  IF missing_text <> '' THEN
	RAISE EXCEPTION 'ObservApp schema incomplete:%', missing_text;
  END IF;
END
$observapp_schema$;

DO $observation_sessions$
DECLARE
  missing_text text := '';
BEGIN
  IF to_regclass('public.observation_sessions') IS NULL THEN
	RAISE EXCEPTION 'Missing table: public.observation_sessions';
  END IF;

  -- Columnas y tipos contractuales usados por ObservationSession.cs.
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='id' AND data_type='uuid') THEN missing_text := missing_text || ', invalid/missing id (uuid)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='user_id' AND data_type='uuid') THEN missing_text := missing_text || ', invalid/missing user_id (uuid)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='date' AND udt_name='timestamptz') THEN missing_text := missing_text || ', invalid/missing date (timestamptz)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='title' AND data_type='text') THEN missing_text := missing_text || ', invalid/missing title (text)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='notes' AND data_type='text') THEN missing_text := missing_text || ', invalid/missing notes (text)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='latitude' AND udt_name='float8') THEN missing_text := missing_text || ', invalid/missing latitude (double precision)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='longitude' AND udt_name='float8') THEN missing_text := missing_text || ', invalid/missing longitude (double precision)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='location_name' AND data_type='text') THEN missing_text := missing_text || ', invalid/missing location_name (text)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='altitude_m' AND udt_name='float8') THEN missing_text := missing_text || ', invalid/missing altitude_m (double precision)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='seeing' AND udt_name='int4') THEN missing_text := missing_text || ', invalid/missing seeing (integer)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='transparency' AND udt_name='int4') THEN missing_text := missing_text || ', invalid/missing transparency (integer)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='targets' AND udt_name='jsonb') THEN missing_text := missing_text || ', invalid/missing targets (jsonb)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='created_at' AND udt_name='timestamptz') THEN missing_text := missing_text || ', invalid/missing created_at (timestamptz)'; END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='observation_sessions' AND column_name='updated_at' AND udt_name='timestamptz') THEN missing_text := missing_text || ', invalid/missing updated_at (timestamptz)'; END IF;

  IF NOT EXISTS (
	SELECT 1
	FROM pg_constraint c
	JOIN pg_class t ON t.oid = c.conrelid
	JOIN pg_namespace n ON n.oid = t.relnamespace
	WHERE n.nspname='public'
	  AND t.relname='observation_sessions'
	  AND c.contype='p'
	  AND pg_get_constraintdef(c.oid) LIKE '%(id)%'
  ) THEN missing_text := missing_text || ', missing primary key on id'; END IF;

  IF NOT EXISTS (
	SELECT 1
	FROM pg_constraint c
	JOIN pg_class t ON t.oid = c.conrelid
	JOIN pg_namespace n ON n.oid = t.relnamespace
	WHERE n.nspname='public'
	  AND t.relname='observation_sessions'
	  AND c.contype='f'
	  AND pg_get_constraintdef(c.oid) LIKE '%user_id%auth.users%'
  ) THEN missing_text := missing_text || ', missing/invalid foreign key user_id -> auth.users(id)'; END IF;

  IF NOT EXISTS (
	SELECT 1
	FROM pg_tables
	WHERE schemaname='public'
	  AND tablename='observation_sessions'
	  AND rowsecurity
  ) THEN missing_text := missing_text || ', RLS is disabled'; END IF;

  IF NOT EXISTS (SELECT 1 FROM pg_policies WHERE schemaname='public' AND tablename='observation_sessions' AND cmd='SELECT' AND permissive='PERMISSIVE') THEN missing_text := missing_text || ', missing SELECT RLS policy'; END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_policies WHERE schemaname='public' AND tablename='observation_sessions' AND cmd='INSERT' AND permissive='PERMISSIVE') THEN missing_text := missing_text || ', missing INSERT RLS policy'; END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_policies WHERE schemaname='public' AND tablename='observation_sessions' AND cmd='UPDATE' AND permissive='PERMISSIVE') THEN missing_text := missing_text || ', missing UPDATE RLS policy'; END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_policies WHERE schemaname='public' AND tablename='observation_sessions' AND cmd='DELETE' AND permissive='PERMISSIVE') THEN missing_text := missing_text || ', missing DELETE RLS policy'; END IF;

  IF NOT has_table_privilege('authenticated', 'public.observation_sessions', 'SELECT') THEN missing_text := missing_text || ', missing authenticated SELECT privilege'; END IF;
  IF NOT has_table_privilege('authenticated', 'public.observation_sessions', 'INSERT') THEN missing_text := missing_text || ', missing authenticated INSERT privilege'; END IF;
  IF NOT has_table_privilege('authenticated', 'public.observation_sessions', 'UPDATE') THEN missing_text := missing_text || ', missing authenticated UPDATE privilege'; END IF;
  IF NOT has_table_privilege('authenticated', 'public.observation_sessions', 'DELETE') THEN missing_text := missing_text || ', missing authenticated DELETE privilege'; END IF;

  IF NOT EXISTS (
	SELECT 1
	FROM pg_trigger tr
	JOIN pg_class t ON t.oid = tr.tgrelid
	JOIN pg_namespace n ON n.oid = t.relnamespace
	WHERE n.nspname='public'
	  AND t.relname='observation_sessions'
	  AND tr.tgname='update_observation_sessions_updated_at_trigger'
	  AND NOT tr.tgisinternal
  ) THEN missing_text := missing_text || ', missing updated_at trigger'; END IF;

  IF missing_text <> '' THEN
	RAISE EXCEPTION 'Observation sessions schema incomplete:%', missing_text;
  END IF;
END
$observation_sessions$;

DO $observation_payload$
DECLARE
  v_user_id uuid;
  v_id uuid;
BEGIN
  -- Comprueba el payload real que usa la API. No crea ni modifica ninguna fila.
  IF auth.uid() IS NOT NULL THEN
	v_user_id := auth.uid();
	v_id := gen_random_uuid();

	BEGIN
	  INSERT INTO public.observation_sessions (
		id, user_id, date, title, notes, latitude, longitude, location_name,
		altitude_m, seeing, transparency, targets, created_at, updated_at
	  ) VALUES (
		v_id, v_user_id, now(), '__observapp_schema_probe__', '', 40.0, -3.0,
		'__schema_probe__', 700.0, 3, 3, '[]'::jsonb, now(), now()
	  );

	  DELETE FROM public.observation_sessions
	  WHERE id = v_id
		AND user_id = v_user_id
		AND title = '__observapp_schema_probe__';
	EXCEPTION WHEN OTHERS THEN
	  RAISE EXCEPTION 'Observation payload round-trip failed: SQLSTATE=%, message=%', SQLSTATE, SQLERRM;
	END;
  ELSE
	RAISE NOTICE 'Observation payload round-trip skipped: execute in an authenticated Supabase session to test INSERT/DELETE.';
  END IF;
END
$observation_payload$;

NOTIFY pgrst, 'reload schema';

SELECT
  'public.observation_sessions' AS object_name,
  column_name,
  data_type,
  udt_name,
  is_nullable,
  column_default
FROM information_schema.columns
WHERE table_schema='public'
  AND table_name='observation_sessions'
ORDER BY ordinal_position;

SELECT
  'public.observation_sessions' AS object_name,
  policyname,
  cmd,
  permissive,
  roles,
  qual,
  with_check
FROM pg_policies
WHERE schemaname='public'
  AND tablename='observation_sessions'
ORDER BY cmd, policyname;
