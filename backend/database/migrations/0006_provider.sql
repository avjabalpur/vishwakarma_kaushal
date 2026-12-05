-- 0006: provider profiles, services, languages, work photos.

CREATE TABLE providers (
  id                     uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id                uuid NOT NULL UNIQUE REFERENCES users (id),
  display_name           text NOT NULL CHECK (char_length(display_name) BETWEEN 2 AND 100),
  business_name          text CHECK (char_length(business_name) <= 120),
  bio                    text CHECK (char_length(bio) <= 1000),
  experience_years       smallint CHECK (experience_years BETWEEN 0 AND 80),
  profile_photo_file_id  uuid REFERENCES files (id),
  base_location          geography(Point, 4326),
  base_region_id         uuid REFERENCES regions (id),
  service_radius_km      smallint NOT NULL DEFAULT 10 CHECK (service_radius_km BETWEEN 1 AND 100),
  status                 text NOT NULL DEFAULT 'onboarding'
                           CHECK (status IN ('onboarding', 'approved', 'suspended', 'deactivated')),
  is_available           boolean NOT NULL DEFAULT true,
  approved_at            timestamptz,
  suspended_at           timestamptz,
  suspension_reason      text,
  rating_avg             numeric(3, 2) NOT NULL DEFAULT 0 CHECK (rating_avg BETWEEN 0 AND 5),
  rating_count           integer NOT NULL DEFAULT 0 CHECK (rating_count >= 0),
  completed_jobs_count   integer NOT NULL DEFAULT 0 CHECK (completed_jobs_count >= 0),
  version                integer NOT NULL DEFAULT 1,
  created_at             timestamptz NOT NULL DEFAULT now(),
  updated_at             timestamptz NOT NULL DEFAULT now(),
  deleted_at             timestamptz,
  CHECK (status <> 'approved' OR (approved_at IS NOT NULL AND base_location IS NOT NULL)),
  CHECK (status <> 'suspended' OR (suspended_at IS NOT NULL AND suspension_reason IS NOT NULL))
);
CREATE INDEX ix_providers_search_location ON providers USING gist (base_location)
  WHERE status = 'approved' AND is_available AND deleted_at IS NULL;
CREATE INDEX ix_providers_name_trgm ON providers USING gin (display_name gin_trgm_ops)
  WHERE status = 'approved' AND deleted_at IS NULL;
CREATE INDEX ix_providers_photo ON providers (profile_photo_file_id) WHERE profile_photo_file_id IS NOT NULL;
CREATE INDEX ix_providers_region ON providers (base_region_id) WHERE base_region_id IS NOT NULL;
CREATE TRIGGER trg_providers_updated_at BEFORE UPDATE ON providers
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE provider_services (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id      uuid NOT NULL REFERENCES providers (id),
  category_id      uuid NOT NULL REFERENCES categories (id),
  pricing_type     text NOT NULL CHECK (pricing_type IN (
                     'per_visit', 'per_hour', 'per_day', 'fixed', 'per_unit', 'starting_from', 'on_inspection')),
  price_min_paise  bigint CHECK (price_min_paise >= 0),
  price_max_paise  bigint CHECK (price_max_paise >= 0),
  unit             text CHECK (char_length(unit) <= 30),
  notes            text CHECK (char_length(notes) <= 500),
  is_active        boolean NOT NULL DEFAULT true,
  created_at       timestamptz NOT NULL DEFAULT now(),
  updated_at       timestamptz NOT NULL DEFAULT now(),
  UNIQUE (provider_id, category_id),
  CHECK (pricing_type = 'on_inspection' OR price_min_paise IS NOT NULL),
  CHECK (price_max_paise IS NULL OR price_max_paise >= price_min_paise),
  CHECK (pricing_type <> 'per_unit' OR unit IS NOT NULL)
);
CREATE INDEX ix_provider_services_category ON provider_services (category_id, provider_id) WHERE is_active;
CREATE TRIGGER trg_provider_services_updated_at BEFORE UPDATE ON provider_services
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE provider_languages (
  provider_id  uuid NOT NULL REFERENCES providers (id) ON DELETE CASCADE,
  locale       text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  PRIMARY KEY (provider_id, locale)
);

CREATE TABLE work_photos (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id  uuid NOT NULL REFERENCES providers (id),
  category_id  uuid REFERENCES categories (id),
  file_id      uuid NOT NULL UNIQUE REFERENCES files (id),
  caption      text CHECK (char_length(caption) <= 200),
  sort_order   integer NOT NULL DEFAULT 0,
  created_at   timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_work_photos_provider ON work_photos (provider_id, sort_order);
CREATE INDEX ix_work_photos_category ON work_photos (category_id) WHERE category_id IS NOT NULL;
