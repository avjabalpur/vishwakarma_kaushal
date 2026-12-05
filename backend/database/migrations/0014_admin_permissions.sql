-- 0014: permission to block and unblock user accounts (admin panel), granted to the admin role.

INSERT INTO permissions (code, description) VALUES
  ('users.status.manage', 'Block and unblock user accounts')
ON CONFLICT (code) DO NOTHING;

INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'users.status.manage')
ON CONFLICT DO NOTHING;

-- Admin user search by name.
CREATE INDEX IF NOT EXISTS ix_users_display_name_trgm ON users USING gin (display_name gin_trgm_ops);
