-- Verifica que observation_sessions quedó alineada con el modelo actual de ObservApp.

DO $$
BEGIN
  IF NOT EXISTS (
	SELECT 1
	FROM information_schema.columns
	WHERE table_schema = 'public'
	  AND table_name = 'observation_sessions'
	  AND column_name = 'altitude_m'
  ) THEN
	RAISE EXCEPTION 'Missing column: public.observation_sessions.altitude_m';
  END IF;

  IF NOT EXISTS (
	SELECT 1
	FROM information_schema.columns
	WHERE table_schema = 'public'
	  AND table_name = 'observation_sessions'
	  AND column_name = 'targets'
	  AND data_type = 'jsonb'
  ) THEN
	RAISE EXCEPTION 'Missing/invalid column: public.observation_sessions.targets must be jsonb';
  END IF;

  IF NOT has_table_privilege('authenticated', 'public.observation_sessions', 'SELECT') OR
	 NOT has_table_privilege('authenticated', 'public.observation_sessions', 'INSERT') OR
	 NOT has_table_privilege('authenticated', 'public.observation_sessions', 'UPDATE') OR
	 NOT has_table_privilege('authenticated', 'public.observation_sessions', 'DELETE') THEN
	RAISE EXCEPTION 'Missing privileges: authenticated on public.observation_sessions';
  END IF;
END
$$;

NOTIFY pgrst, 'reload schema';
