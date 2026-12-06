-- 0017: where we operate is managed by admins (decision 2026-12-06).
-- Each city has an operating status instead of is_active:
--   hidden      not offered anywhere (default for every city)
--   onboarding  professionals can register; customers cannot search or book yet
--   live        open to professionals and customers
-- service_radius_km: a customer's GPS point within this distance of the city's centre counts as that city.
-- States carry no status of their own: a state is shown when at least one of its cities is.

ALTER TABLE regions
  ADD COLUMN operating_status text NOT NULL DEFAULT 'hidden'
    CHECK (operating_status IN ('hidden', 'onboarding', 'live')),
  ADD COLUMN service_radius_km smallint NOT NULL DEFAULT 25 CHECK (service_radius_km BETWEEN 1 AND 200);

-- Keep today's behaviour: active cities become live.
UPDATE regions SET operating_status = 'live' WHERE kind = 'city' AND is_active;

-- A city needs a centre point before it can be offered.
ALTER TABLE regions ADD CONSTRAINT ck_regions_operating_center
  CHECK (operating_status = 'hidden' OR center IS NOT NULL);

ALTER TABLE regions DROP COLUMN is_active;

CREATE INDEX ix_regions_operating ON regions (operating_status) WHERE kind = 'city' AND operating_status <> 'hidden';
CREATE INDEX ix_regions_parent ON regions (parent_id) WHERE parent_id IS NOT NULL;
