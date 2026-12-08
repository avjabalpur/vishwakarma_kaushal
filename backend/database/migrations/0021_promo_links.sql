-- 0021: QR codes for promotion (decision 2026-12-08).
-- A QR code holds a short link /q/{code}; the site looks up where the code points now and redirects there. So the target
-- can change after printing, a code can be paused or end, and scans are counted.
--   code         6 characters without look-alikes (no 0/O, 1/I/L)
--   target_path  a page of our own site only, never another website
-- Scans are stored as a count per day (Asia/Kolkata): no IP address, device or other personal data.

CREATE TABLE promo_links (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  code         text NOT NULL UNIQUE CHECK (code ~ '^[A-HJKMNP-Z2-9]{6}$'),
  name         text NOT NULL CHECK (char_length(name) BETWEEN 1 AND 120),
  target_path  text NOT NULL CHECK (target_path ~ '^/([^/\\].*)?$' AND char_length(target_path) <= 200),
  is_active    boolean NOT NULL DEFAULT true,
  starts_at    timestamptz,
  ends_at      timestamptz,
  created_by   uuid NOT NULL REFERENCES users (id),
  updated_by   uuid NOT NULL REFERENCES users (id),
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now(),
  CHECK (starts_at IS NULL OR ends_at IS NULL OR starts_at < ends_at)
);
CREATE INDEX ix_promo_links_created ON promo_links (created_at DESC);
CREATE INDEX ix_promo_links_created_by ON promo_links (created_by);
CREATE INDEX ix_promo_links_updated_by ON promo_links (updated_by);
CREATE TRIGGER trg_promo_links_updated_at BEFORE UPDATE ON promo_links
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE promo_link_daily_scans (
  link_id  uuid NOT NULL REFERENCES promo_links (id) ON DELETE CASCADE,
  day      date NOT NULL,
  scans    integer NOT NULL DEFAULT 0 CHECK (scans >= 0),
  PRIMARY KEY (link_id, day)
);

INSERT INTO permissions (code, description) VALUES
  ('promotions.manage', 'Create and change promotion QR codes')
ON CONFLICT (code) DO NOTHING;

INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'promotions.manage')
ON CONFLICT DO NOTHING;
