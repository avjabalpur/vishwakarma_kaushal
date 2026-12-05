-- 0001: extensions and shared functions. All tables live in the default "public" schema
-- (decision 2026-12-05). See docs/architecture/database-design.md sections 2-3.

CREATE EXTENSION IF NOT EXISTS postgis;
CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE EXTENSION IF NOT EXISTS pg_stat_statements;   -- statistics also need shared_preload_libraries (server setting)

-- Keeps updated_at current on every UPDATE. Attached per table in later migrations.
CREATE OR REPLACE FUNCTION public.set_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
  NEW.updated_at := now();
  RETURN NEW;
END $$;
