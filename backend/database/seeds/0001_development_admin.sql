-- DEVELOPMENT ONLY. Runs at startup when Database:SeedDevelopmentData is true; the API refuses to
-- run seeds in Production. Every statement is idempotent, so this runs safely on every start.
--
-- Development administrator. Sign in with phone +91 99999 99999 and the fixed OTP 010101.
-- Permissions belong to roles, so the user gets every role (including super_admin), which together cover every permission.

INSERT INTO users (phone_e164, display_name, preferred_locale)
VALUES ('+919999999999', 'Development Admin', 'en')
ON CONFLICT (phone_e164) WHERE status <> 'deleted' DO NOTHING;

INSERT INTO user_roles (user_id, role_code)
SELECT u.id, r.code
FROM users u
CROSS JOIN roles r
WHERE u.phone_e164 = '+919999999999' AND u.status <> 'deleted'
ON CONFLICT (user_id, role_code) DO NOTHING;
