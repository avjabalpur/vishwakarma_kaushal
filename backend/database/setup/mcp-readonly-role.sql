-- Local development only: a read-only role for the Claude Code PostgreSQL MCP server.
-- Read-only is enforced by PostgreSQL itself (the role can only SELECT), not just by the MCP server.
-- Run as postgres, connected to the vishwakarma_kaushal database. Safe to re-run.

DO $$
BEGIN
  IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'vk_mcp_readonly') THEN
    CREATE ROLE vk_mcp_readonly LOGIN PASSWORD 'mcp_readonly';
  END IF;
END $$;

ALTER ROLE vk_mcp_readonly SET default_transaction_read_only = on;
ALTER ROLE vk_mcp_readonly CONNECTION LIMIT 5;
GRANT CONNECT ON DATABASE vishwakarma_kaushal TO vk_mcp_readonly;

GRANT USAGE ON SCHEMA public TO vk_mcp_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO vk_mcp_readonly;
-- tables created later by migrations (which run as postgres locally) are readable too
ALTER DEFAULT PRIVILEGES FOR ROLE postgres IN SCHEMA public GRANT SELECT ON TABLES TO vk_mcp_readonly;
