-- Añade altitud opcional (metros sobre el nivel del mar) a las sesiones de observación.
-- Prerrequisito para versiones de la app que persisten este dato en observation_sessions.

ALTER TABLE public.observation_sessions
  ADD COLUMN IF NOT EXISTS altitude_m DOUBLE PRECISION;

NOTIFY pgrst, 'reload schema';
