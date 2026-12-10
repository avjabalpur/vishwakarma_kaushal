-- 0031: the professional's portfolio (decision 2026-12-10).
--   * A professional shows their past work as projects: a title, the service, a short description, where and when,
--     and up to 6 photos each (work_photos, unused until now). Up to 20 projects.
--   * Projects are published at once and shown on the professional's public page once they are approved. Admins can
--     hide an unsuitable project with a reason (the professional is told) and restore it.
--   * Photos are labelled "shared by the professional": the platform does not check them. Hidden metadata (GPS
--     location, camera details) is removed when a photo is uploaded.
-- work_photos was empty when this ran.

CREATE TABLE portfolio_projects (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id    uuid NOT NULL REFERENCES providers (id),
  category_id    uuid REFERENCES categories (id),        -- the service the work was for (optional)
  title          text NOT NULL CHECK (char_length(title) BETWEEN 3 AND 100),
  description    text CHECK (char_length(description) <= 1000),
  place          text CHECK (char_length(place) <= 80),  -- town or area only, never a customer's address
  work_year      smallint CHECK (work_year BETWEEN 1950 AND 2100),
  status         text NOT NULL DEFAULT 'published' CHECK (status IN ('published', 'hidden')),
  hidden_reason  text CHECK (char_length(hidden_reason) <= 500),
  hidden_by      uuid REFERENCES users (id),
  hidden_at      timestamptz,
  version        integer NOT NULL DEFAULT 1,
  created_at     timestamptz NOT NULL DEFAULT now(),
  updated_at     timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ck_portfolio_projects_hidden CHECK (status <> 'hidden' OR (hidden_reason IS NOT NULL AND hidden_by IS NOT NULL AND hidden_at IS NOT NULL))
);

CREATE INDEX ix_portfolio_projects_provider ON portfolio_projects (provider_id, created_at DESC);
CREATE INDEX ix_portfolio_projects_category ON portfolio_projects (category_id) WHERE category_id IS NOT NULL;
CREATE INDEX ix_portfolio_projects_hidden_by ON portfolio_projects (hidden_by) WHERE hidden_by IS NOT NULL;
CREATE TRIGGER trg_portfolio_projects_updated_at BEFORE UPDATE ON portfolio_projects
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- Each work photo belongs to one project; deleting the project deletes its photo rows (the files are removed by the API).
ALTER TABLE work_photos
  ADD COLUMN project_id uuid NOT NULL REFERENCES portfolio_projects (id) ON DELETE CASCADE;

CREATE INDEX ix_work_photos_project ON work_photos (project_id, sort_order);
