-- Alinea observation_sessions con el modelo actual de ObservApp.
-- Aplicar después de 20260818150000_init_schema.sql (o de la migración histórica).

ALTER TABLE public.observation_sessions
  ADD COLUMN IF NOT EXISTS altitude_m DOUBLE PRECISION;

-- Las instalaciones históricas podían tener targets como TEXT o carecer de la columna.
ALTER TABLE public.observation_sessions
  ADD COLUMN IF NOT EXISTS targets JSONB DEFAULT '[]'::jsonb;

DO $target_type$
BEGIN
  IF EXISTS (
	SELECT 1
	FROM information_schema.columns
	WHERE table_schema = 'public'
	  AND table_name = 'observation_sessions'
	  AND column_name = 'targets'
	  AND data_type <> 'jsonb'
  ) THEN
	ALTER TABLE public.observation_sessions
	  ALTER COLUMN targets DROP DEFAULT;

	ALTER TABLE public.observation_sessions
	  ALTER COLUMN targets TYPE JSONB
	  USING CASE
		WHEN targets IS NULL OR btrim(targets::text) = '' THEN '[]'::jsonb
		ELSE targets::text::jsonb
	  END;
  END IF;
END
$target_type$;

UPDATE public.observation_sessions
SET targets = '[]'::jsonb
WHERE targets IS NULL;

ALTER TABLE public.observation_sessions
  ALTER COLUMN targets SET DEFAULT '[]'::jsonb,
  ALTER COLUMN targets SET NOT NULL;

ALTER TABLE public.observation_sessions ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "Users see own sessions" ON public.observation_sessions;
DROP POLICY IF EXISTS "Users can insert own sessions" ON public.observation_sessions;
DROP POLICY IF EXISTS "Users can update own sessions" ON public.observation_sessions;
DROP POLICY IF EXISTS "Users can delete own sessions" ON public.observation_sessions;

CREATE POLICY "Users see own sessions"
  ON public.observation_sessions FOR SELECT
  USING (auth.uid() = user_id);

CREATE POLICY "Users can insert own sessions"
  ON public.observation_sessions FOR INSERT
  WITH CHECK (auth.uid() = user_id);

CREATE POLICY "Users can update own sessions"
  ON public.observation_sessions FOR UPDATE
  USING (auth.uid() = user_id)
  WITH CHECK (auth.uid() = user_id);

CREATE POLICY "Users can delete own sessions"
  ON public.observation_sessions FOR DELETE
  USING (auth.uid() = user_id);

CREATE OR REPLACE FUNCTION public.update_observation_sessions_updated_at()
RETURNS TRIGGER AS $$
BEGIN
  NEW.updated_at = NOW();
  RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS update_observation_sessions_updated_at_trigger
  ON public.observation_sessions;

CREATE TRIGGER update_observation_sessions_updated_at_trigger
BEFORE UPDATE ON public.observation_sessions
FOR EACH ROW
EXECUTE FUNCTION public.update_observation_sessions_updated_at();

GRANT SELECT, INSERT, UPDATE, DELETE ON public.observation_sessions TO authenticated;

NOTIFY pgrst, 'reload schema';
