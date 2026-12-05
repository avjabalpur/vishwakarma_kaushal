-- 0012: history and audit tables are append-only for the API role,
-- and the migration history is read-only (the /health/ready check reads it).
-- Skipped when the role does not exist (e.g. throwaway test databases).

DO $$
BEGIN
  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'vk_app') THEN
    REVOKE INSERT, UPDATE, DELETE ON public.schema_migrations  FROM vk_app;
    REVOKE UPDATE, DELETE ON audit_log                   FROM vk_app;
    REVOKE UPDATE, DELETE ON verification_application_events   FROM vk_app;
    REVOKE UPDATE, DELETE ON booking_events        FROM vk_app;
  END IF;
END $$;
