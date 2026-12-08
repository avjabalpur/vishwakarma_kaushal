-- 0020: announcements that admins show on the website and in the professional panel (decision 2026-12-08).
--   audience  everyone   website and professional panel
--             guests     website, signed-out visitors
--             customers  website, signed-in visitors
--             providers  professional panel
--   region_id  optional: only for people in that city (professionals by their base city). Visitors whose city is not
--              known yet see only announcements without a city.
-- One banner per place is shown: the active one with the highest priority, then the newest.
-- Links point to pages of our own site only (a path such as /services), never to other websites.

CREATE TABLE announcements (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  title_en       text NOT NULL CHECK (char_length(title_en) BETWEEN 1 AND 120),
  title_hi       text CHECK (char_length(title_hi) BETWEEN 1 AND 120),        -- null: English is shown
  body_en        text CHECK (char_length(body_en) BETWEEN 1 AND 500),
  body_hi        text CHECK (char_length(body_hi) BETWEEN 1 AND 500),
  link_path      text CHECK (link_path ~ '^/([^/\\].*)?$' AND char_length(link_path) <= 200),
  link_label_en  text CHECK (char_length(link_label_en) BETWEEN 1 AND 40),
  link_label_hi  text CHECK (char_length(link_label_hi) BETWEEN 1 AND 40),
  tone           text NOT NULL DEFAULT 'info' CHECK (tone IN ('info', 'offer', 'warning')),
  audience       text NOT NULL DEFAULT 'everyone' CHECK (audience IN ('everyone', 'guests', 'customers', 'providers')),
  region_id      uuid REFERENCES regions (id),
  starts_at      timestamptz,                                                 -- null: from now
  ends_at        timestamptz,                                                 -- null: until switched off
  priority       smallint NOT NULL DEFAULT 0 CHECK (priority BETWEEN 0 AND 100),
  is_dismissible boolean NOT NULL DEFAULT true,
  is_active      boolean NOT NULL DEFAULT true,
  created_by     uuid NOT NULL REFERENCES users (id),
  updated_by     uuid NOT NULL REFERENCES users (id),
  created_at     timestamptz NOT NULL DEFAULT now(),
  updated_at     timestamptz NOT NULL DEFAULT now(),
  CHECK (starts_at IS NULL OR ends_at IS NULL OR starts_at < ends_at),
  CHECK (link_path IS NOT NULL OR (link_label_en IS NULL AND link_label_hi IS NULL))
);
CREATE INDEX ix_announcements_active ON announcements (priority DESC, created_at DESC) WHERE is_active;
CREATE INDEX ix_announcements_region ON announcements (region_id) WHERE region_id IS NOT NULL;
CREATE INDEX ix_announcements_created_by ON announcements (created_by);
CREATE INDEX ix_announcements_updated_by ON announcements (updated_by);
CREATE TRIGGER trg_announcements_updated_at BEFORE UPDATE ON announcements
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

INSERT INTO permissions (code, description) VALUES
  ('announcements.manage', 'Create and change announcements')
ON CONFLICT (code) DO NOTHING;

INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'announcements.manage')
ON CONFLICT DO NOTHING;
