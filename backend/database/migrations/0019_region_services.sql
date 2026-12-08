-- 0019: which services are offered in which city (decision 2026-12-08).
-- service_scope on each city:
--   all       every active service (default, so existing and new cities keep today's behaviour)
--   selected  only the trades and services listed in region_categories
-- A region_categories row may name a trade (covers all its services, including ones added later) or a single service.
-- The global categories.is_active switch always wins. Narrowing a city never touches professionals' services or bookings;
-- the services just stop being offered to new customers there.

ALTER TABLE regions
  ADD COLUMN service_scope text NOT NULL DEFAULT 'all' CHECK (service_scope IN ('all', 'selected'));

CREATE TABLE region_categories (
  region_id    uuid NOT NULL REFERENCES regions (id) ON DELETE CASCADE,
  category_id  uuid NOT NULL REFERENCES categories (id) ON DELETE CASCADE,
  created_at   timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (region_id, category_id)
);
CREATE INDEX ix_region_categories_category ON region_categories (category_id);
