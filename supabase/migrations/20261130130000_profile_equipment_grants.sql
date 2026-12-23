-- Permisos de la Data API para las tablas de perfil y equipo.
-- En este proyecto las tablas nuevas no reciben GRANT automático: sin esto el rol
-- authenticated recibe 42501 (permission denied) aunque las políticas RLS sean correctas.
-- Las filas siguen limitadas al propio usuario por RLS. Idempotente.

GRANT SELECT, INSERT, UPDATE ON public.profiles TO authenticated;
GRANT SELECT, INSERT, UPDATE, DELETE ON public.user_telescopes TO authenticated;
GRANT SELECT, INSERT, UPDATE, DELETE ON public.user_eyepieces TO authenticated;
GRANT SELECT, INSERT, UPDATE, DELETE ON public.user_cameras TO authenticated;
GRANT SELECT, INSERT, DELETE ON public.user_telescope_eyepieces TO authenticated;

NOTIFY pgrst, 'reload schema';
