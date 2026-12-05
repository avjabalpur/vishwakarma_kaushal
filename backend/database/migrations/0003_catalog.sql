-- 0003: catalog (service categories and regions, with translations).

CREATE TABLE categories (
  id          uuid PRIMARY KEY DEFAULT uuidv7(),
  parent_id   uuid REFERENCES categories (id),
  slug        text NOT NULL UNIQUE CHECK (slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'),
  icon        text,
  sort_order  integer NOT NULL DEFAULT 0,
  is_active   boolean NOT NULL DEFAULT true,
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now(),
  CHECK (parent_id IS NULL OR parent_id <> id)
);
CREATE INDEX ix_categories_parent ON categories (parent_id, sort_order);
CREATE TRIGGER trg_categories_updated_at BEFORE UPDATE ON categories
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE category_translations (
  category_id  uuid NOT NULL REFERENCES categories (id) ON DELETE CASCADE,
  locale       text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  name         text NOT NULL CHECK (char_length(name) BETWEEN 1 AND 120),
  description  text,
  is_reviewed  boolean NOT NULL DEFAULT false,
  PRIMARY KEY (category_id, locale)
);
CREATE INDEX ix_category_translations_name_trgm ON category_translations USING gin (name gin_trgm_ops);

CREATE TABLE regions (
  id          uuid PRIMARY KEY DEFAULT uuidv7(),
  parent_id   uuid REFERENCES regions (id),
  kind        text NOT NULL CHECK (kind IN ('state', 'district', 'city', 'locality')),
  slug        text NOT NULL CHECK (slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'),
  center      geography(Point, 4326),
  boundary    geography(MultiPolygon, 4326),
  is_active   boolean NOT NULL DEFAULT false,
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now(),
  CHECK (parent_id IS NULL OR parent_id <> id)
);
-- slugs are unique among siblings; top-level (state) slugs are unique too
CREATE UNIQUE INDEX ux_regions_parent_slug ON regions (parent_id, slug) WHERE parent_id IS NOT NULL;
CREATE UNIQUE INDEX ux_regions_root_slug ON regions (slug) WHERE parent_id IS NULL;
CREATE INDEX ix_regions_boundary ON regions USING gist (boundary);
CREATE TRIGGER trg_regions_updated_at BEFORE UPDATE ON regions
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE region_translations (
  region_id  uuid NOT NULL REFERENCES regions (id) ON DELETE CASCADE,
  locale     text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  name       text NOT NULL CHECK (char_length(name) BETWEEN 1 AND 120),
  is_reviewed  boolean NOT NULL DEFAULT false,
  PRIMARY KEY (region_id, locale)
);
