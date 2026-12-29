-- 0044: Super Admin (decision 2026-12-29). Only a Super Admin adds or removes admins, manages roles and changes settings.
--   * The Super Admin can do everything an administrator can. A migration that gives the admin role a new permission
--     gives it to super_admin as well.
--   * users.roles.manage and settings.manage belong to super_admin only: they are taken away from every other role here,
--     and the API refuses to add them again (Permissions.Reserved).
--   * Nobody is promoted here. Development gets its Super Admin from the seed; a server uses setup/first_super_admin.psql.

INSERT INTO roles (code, name, description, is_system) VALUES
  ('super_admin', 'Super Admin', 'Adds and removes admins, manages roles and changes settings, on top of everything an administrator can do.', true);

UPDATE roles SET description = 'Daily platform work. Cannot manage roles, change settings or block other admins.' WHERE code = 'admin';

INSERT INTO role_permissions (role_code, permission_code)
SELECT 'super_admin', permission_code FROM role_permissions WHERE role_code = 'admin'
UNION
SELECT 'super_admin', code FROM permissions WHERE code IN ('users.roles.manage', 'settings.manage');

DELETE FROM role_permissions
WHERE permission_code IN ('users.roles.manage', 'settings.manage') AND role_code <> 'super_admin';
