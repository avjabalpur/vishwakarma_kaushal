-- 0002: identity (users, roles & permissions, OTP, refresh tokens, consents).
-- Addresses are created in 0004 because they reference regions.
-- See docs/architecture/database-design.md section 4.

CREATE TABLE users (
  id                uuid PRIMARY KEY DEFAULT uuidv7(),
  phone_e164        text NOT NULL CHECK (phone_e164 ~ '^\+[1-9][0-9]{7,14}$'),
  display_name      text CHECK (char_length(display_name) BETWEEN 1 AND 100),
  preferred_locale  text NOT NULL DEFAULT 'en' CHECK (preferred_locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  status            text NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'blocked', 'deleted')),
  -- Changed whenever access must be cut off immediately (roles changed, blocked, "log out everywhere").
  -- Every access token carries it; a token with an old stamp is rejected.
  security_stamp    uuid NOT NULL DEFAULT gen_random_uuid(),
  last_login_at     timestamptz,
  created_at        timestamptz NOT NULL DEFAULT now(),
  updated_at        timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX ux_users_phone ON users (phone_e164) WHERE status <> 'deleted';
CREATE TRIGGER trg_users_updated_at BEFORE UPDATE ON users
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- Roles are data: adding a role is an INSERT, not a migration.
CREATE TABLE roles (
  code         text PRIMARY KEY CHECK (code ~ '^[a-z]+(_[a-z]+)*$'),
  name         text NOT NULL CHECK (char_length(name) BETWEEN 1 AND 60),
  description  text,
  is_system    boolean NOT NULL DEFAULT false,      -- system roles cannot be deleted
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE TRIGGER trg_roles_updated_at BEFORE UPDATE ON roles
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- Permissions are defined by code (the API checks them), so they are added by migrations.
CREATE TABLE permissions (
  code         text PRIMARY KEY CHECK (code ~ '^[a-z_]+(\.[a-z_]+)+$'),
  description  text NOT NULL
);

CREATE TABLE role_permissions (
  role_code        text NOT NULL REFERENCES roles (code) ON DELETE CASCADE,
  permission_code  text NOT NULL REFERENCES permissions (code),
  PRIMARY KEY (role_code, permission_code)
);
CREATE INDEX ix_role_permissions_permission ON role_permissions (permission_code);

CREATE TABLE user_roles (
  user_id     uuid NOT NULL REFERENCES users (id),
  role_code   text NOT NULL REFERENCES roles (code),
  granted_at  timestamptz NOT NULL DEFAULT now(),
  granted_by  uuid REFERENCES users (id),           -- null when self-assigned (customer, provider)
  PRIMARY KEY (user_id, role_code)
);
CREATE INDEX ix_user_roles_role ON user_roles (role_code);
CREATE INDEX ix_user_roles_granted_by ON user_roles (granted_by) WHERE granted_by IS NOT NULL;

CREATE TABLE otp_challenges (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  phone_e164    text NOT NULL CHECK (phone_e164 ~ '^\+[1-9][0-9]{7,14}$'),
  code_hash     text NOT NULL,
  purpose       text NOT NULL DEFAULT 'login' CHECK (purpose IN ('login')),
  attempts      smallint NOT NULL DEFAULT 0 CHECK (attempts BETWEEN 0 AND 5),
  expires_at    timestamptz NOT NULL,
  consumed_at   timestamptz,
  request_ip    inet,
  created_at    timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_otp_phone_created ON otp_challenges (phone_e164, created_at DESC);
CREATE INDEX ix_otp_expires ON otp_challenges (expires_at);

-- Refresh tokens for web and mobile. One "family" = one login on one device;
-- every refresh rotates the token within the family.
CREATE TABLE refresh_tokens (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id       uuid NOT NULL REFERENCES users (id),
  family_id     uuid NOT NULL,
  client_type   text NOT NULL CHECK (client_type IN ('web', 'mobile')),
  token_hash    bytea NOT NULL UNIQUE,                       -- SHA-256 of the token; the token itself is never stored
  user_agent    text CHECK (char_length(user_agent) <= 300),
  created_at    timestamptz NOT NULL DEFAULT now(),
  expires_at    timestamptz NOT NULL,
  rotated_at    timestamptz,                                  -- set when exchanged for a new token
  revoked_at    timestamptz,
  replaced_by   uuid REFERENCES refresh_tokens (id)
);
CREATE INDEX ix_refresh_user_active ON refresh_tokens (user_id) WHERE revoked_at IS NULL;
CREATE INDEX ix_refresh_family ON refresh_tokens (family_id);
CREATE INDEX ix_refresh_expires ON refresh_tokens (expires_at);
CREATE INDEX ix_refresh_replaced_by ON refresh_tokens (replaced_by) WHERE replaced_by IS NOT NULL;

CREATE TABLE consents (
  id              uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id         uuid NOT NULL REFERENCES users (id),
  consent_type    text NOT NULL CHECK (consent_type IN ('terms', 'privacy', 'document_verification')),
  policy_version  text NOT NULL,
  granted_at      timestamptz NOT NULL DEFAULT now(),
  withdrawn_at    timestamptz
);
CREATE INDEX ix_consents_user ON consents (user_id, consent_type);

-- ---------------------------------------------------------------------------
-- System roles and permissions.
-- Permission codes must match VishwakarmaKaushal.Application Permissions constants.
-- ---------------------------------------------------------------------------

INSERT INTO roles (code, name, description, is_system) VALUES
  ('customer', 'Customer', 'Anyone who signs up. Can request and book services.', true),
  ('provider', 'Provider', 'A professional who has started onboarding. Listing and taking work also require an approved application.', true),
  ('admin',    'Administrator', 'Full platform administration.', true);

INSERT INTO permissions (code, description) VALUES
  -- customer
  ('marketplace.request.create',     'Create service requests'),
  ('marketplace.booking.create',     'Book a provider directly or accept a quotation'),
  ('marketplace.review.create',      'Review a completed booking'),
  ('marketplace.complaint.create',   'Raise a complaint on a booking'),
  -- provider
  ('provider.profile.manage',        'Manage own provider profile, services and work photos'),
  ('verification.apply',             'Submit own verification application and documents'),
  ('marketplace.quotation.create',   'Send quotations for service requests'),
  ('marketplace.booking.fulfil',     'Confirm, start and complete own bookings'),
  -- administration
  ('verification.review',            'View the verification queue and decide applications'),
  ('verification.documents.view',    'View identity and community documents (audited)'),
  ('provider.suspend',               'Suspend and reinstate providers'),
  ('catalog.manage',                 'Manage categories, regions and evidence types'),
  ('marketplace.review.moderate',    'Hide or restore reviews'),
  ('marketplace.complaint.manage',   'Handle complaints'),
  ('users.view',                     'View user accounts'),
  ('users.roles.manage',             'Grant and remove roles'),
  ('audit.view',                     'View the audit log');

INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('customer', 'marketplace.request.create'),
  ('customer', 'marketplace.booking.create'),
  ('customer', 'marketplace.review.create'),
  ('customer', 'marketplace.complaint.create'),
  ('provider', 'provider.profile.manage'),
  ('provider', 'verification.apply'),
  ('provider', 'marketplace.quotation.create'),
  ('provider', 'marketplace.booking.fulfil'),
  ('admin',    'verification.review'),
  ('admin',    'verification.documents.view'),
  ('admin',    'provider.suspend'),
  ('admin',    'catalog.manage'),
  ('admin',    'marketplace.review.moderate'),
  ('admin',    'marketplace.complaint.manage'),
  ('admin',    'users.view'),
  ('admin',    'users.roles.manage'),
  ('admin',    'audit.view');

-- Example (not applied): a future "verifier" role for samaj coordinators needs no migration, only data:
--   INSERT INTO roles (code, name) VALUES ('verifier', 'Verifier');
--   INSERT INTO role_permissions VALUES ('verifier', 'verification.review'), ('verifier', 'verification.documents.view');
