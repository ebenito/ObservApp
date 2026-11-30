-- Perfil de usuario (nick, avatar) y equipo astronómico (telescopios, oculares, cámaras).
-- Idempotente: se puede volver a ejecutar sin efectos.
--
-- Los equipos guardan una copia de sus datos aunque vengan del catálogo local
-- (equipment-catalog.json): catalog_id es solo la referencia y is_manual = true indica
-- que el usuario lo introdujo a mano porque no estaba en el catálogo.

-- 1. Perfil ────────────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS public.profiles (
  user_id UUID PRIMARY KEY REFERENCES auth.users(id) ON DELETE CASCADE,
  email TEXT NOT NULL,
  nick TEXT NOT NULL,
  avatar_id TEXT NOT NULL DEFAULT 'saturn',
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  CONSTRAINT profiles_nick_length CHECK (char_length(nick) BETWEEN 3 AND 24)
);

-- Nick único sin distinguir mayúsculas.
CREATE UNIQUE INDEX IF NOT EXISTS ux_profiles_nick_lower ON public.profiles (lower(nick));

-- 2. Telescopios ───────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS public.user_telescopes (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  catalog_id TEXT NULL,
  brand TEXT NOT NULL DEFAULT '',
  name TEXT NOT NULL,
  optical_type TEXT NOT NULL DEFAULT '',
  aperture_mm DOUBLE PRECISION NOT NULL CHECK (aperture_mm > 0),
  focal_mm DOUBLE PRECISION NOT NULL CHECK (focal_mm > 0),
  is_manual BOOLEAN NOT NULL DEFAULT false,
  is_default BOOLEAN NOT NULL DEFAULT false,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_user_telescopes_user_id ON public.user_telescopes(user_id);

-- 3. Oculares ──────────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS public.user_eyepieces (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  catalog_id TEXT NULL,
  brand TEXT NOT NULL DEFAULT '',
  name TEXT NOT NULL,
  focal_mm DOUBLE PRECISION NOT NULL CHECK (focal_mm > 0),
  afov_deg DOUBLE PRECISION NOT NULL CHECK (afov_deg > 0 AND afov_deg <= 120),
  field_stop_mm DOUBLE PRECISION NULL CHECK (field_stop_mm IS NULL OR field_stop_mm > 0),
  barrel_in DOUBLE PRECISION NULL,
  is_manual BOOLEAN NOT NULL DEFAULT false,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_user_eyepieces_user_id ON public.user_eyepieces(user_id);

-- 4. Qué oculares usa el usuario con cada telescopio (n:m) ─────────────────────
-- Un mismo ocular puede usarse en varios telescopios (p. ej. con adaptador 2"→1,25").
CREATE TABLE IF NOT EXISTS public.user_telescope_eyepieces (
  telescope_id UUID NOT NULL REFERENCES public.user_telescopes(id) ON DELETE CASCADE,
  eyepiece_id UUID NOT NULL REFERENCES public.user_eyepieces(id) ON DELETE CASCADE,
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  PRIMARY KEY (telescope_id, eyepiece_id)
);

CREATE INDEX IF NOT EXISTS idx_user_telescope_eyepieces_user_id ON public.user_telescope_eyepieces(user_id);

-- 5. Cámaras ───────────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS public.user_cameras (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
  catalog_id TEXT NULL,
  brand TEXT NOT NULL DEFAULT '',
  name TEXT NOT NULL,
  pixel_size_um DOUBLE PRECISION NOT NULL CHECK (pixel_size_um > 0),
  width_px INTEGER NOT NULL CHECK (width_px > 0),
  height_px INTEGER NOT NULL CHECK (height_px > 0),
  is_color BOOLEAN NOT NULL DEFAULT true,
  is_manual BOOLEAN NOT NULL DEFAULT false,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_user_cameras_user_id ON public.user_cameras(user_id);

-- 6. Row Level Security ────────────────────────────────────────────────────────
ALTER TABLE public.profiles ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.user_telescopes ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.user_eyepieces ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.user_telescope_eyepieces ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.user_cameras ENABLE ROW LEVEL SECURITY;

-- Perfil: cada usuario ve y edita solo el suyo (sin DELETE: se borra con la cuenta).
DROP POLICY IF EXISTS "Users see own profile" ON public.profiles;
DROP POLICY IF EXISTS "Users can insert own profile" ON public.profiles;
DROP POLICY IF EXISTS "Users can update own profile" ON public.profiles;

CREATE POLICY "Users see own profile"
  ON public.profiles FOR SELECT
  USING (auth.uid() = user_id);

CREATE POLICY "Users can insert own profile"
  ON public.profiles FOR INSERT
  WITH CHECK (auth.uid() = user_id);

CREATE POLICY "Users can update own profile"
  ON public.profiles FOR UPDATE
  USING (auth.uid() = user_id)
  WITH CHECK (auth.uid() = user_id);

-- Comprobar si un nick está libre sin exponer los perfiles ajenos.
CREATE OR REPLACE FUNCTION public.is_nick_available(p_nick TEXT)
RETURNS BOOLEAN
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
  SELECT NOT EXISTS (
    SELECT 1 FROM public.profiles
    WHERE lower(nick) = lower(trim(p_nick))
      AND user_id <> auth.uid()
  );
$$;

REVOKE ALL ON FUNCTION public.is_nick_available(TEXT) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.is_nick_available(TEXT) TO authenticated;

-- Equipo: CRUD solo sobre las filas propias.
DO $$
DECLARE
  t TEXT;
BEGIN
  FOREACH t IN ARRAY ARRAY['user_telescopes', 'user_eyepieces', 'user_cameras']
  LOOP
    EXECUTE format('DROP POLICY IF EXISTS "Users see own %1$s" ON public.%1$I', t);
    EXECUTE format('DROP POLICY IF EXISTS "Users can insert own %1$s" ON public.%1$I', t);
    EXECUTE format('DROP POLICY IF EXISTS "Users can update own %1$s" ON public.%1$I', t);
    EXECUTE format('DROP POLICY IF EXISTS "Users can delete own %1$s" ON public.%1$I', t);

    EXECUTE format('CREATE POLICY "Users see own %1$s" ON public.%1$I FOR SELECT USING (auth.uid() = user_id)', t);
    EXECUTE format('CREATE POLICY "Users can insert own %1$s" ON public.%1$I FOR INSERT WITH CHECK (auth.uid() = user_id)', t);
    EXECUTE format('CREATE POLICY "Users can update own %1$s" ON public.%1$I FOR UPDATE USING (auth.uid() = user_id) WITH CHECK (auth.uid() = user_id)', t);
    EXECUTE format('CREATE POLICY "Users can delete own %1$s" ON public.%1$I FOR DELETE USING (auth.uid() = user_id)', t);
  END LOOP;
END $$;

-- Enlaces telescopio-ocular: además del user_id, ambos extremos deben ser del usuario.
DROP POLICY IF EXISTS "Users see own telescope eyepieces" ON public.user_telescope_eyepieces;
DROP POLICY IF EXISTS "Users can insert own telescope eyepieces" ON public.user_telescope_eyepieces;
DROP POLICY IF EXISTS "Users can delete own telescope eyepieces" ON public.user_telescope_eyepieces;

CREATE POLICY "Users see own telescope eyepieces"
  ON public.user_telescope_eyepieces FOR SELECT
  USING (auth.uid() = user_id);

CREATE POLICY "Users can insert own telescope eyepieces"
  ON public.user_telescope_eyepieces FOR INSERT
  WITH CHECK (
    auth.uid() = user_id
    AND EXISTS (SELECT 1 FROM public.user_telescopes t WHERE t.id = telescope_id AND t.user_id = auth.uid())
    AND EXISTS (SELECT 1 FROM public.user_eyepieces e WHERE e.id = eyepiece_id AND e.user_id = auth.uid())
  );

CREATE POLICY "Users can delete own telescope eyepieces"
  ON public.user_telescope_eyepieces FOR DELETE
  USING (auth.uid() = user_id);

NOTIFY pgrst, 'reload schema';
