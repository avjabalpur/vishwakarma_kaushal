-- 0026: PM Vishwakarma priority in search (decision 2026-12-09).
-- A professional is shown first, with a badge, once an admin has checked their uploaded PM Vishwakarma certificate or
-- ID card (evidence type 'pm_vishwakarma_certificate'). Uploading alone does not give the badge.

ALTER TABLE providers
  ADD COLUMN pm_vishwakarma_verified_at timestamptz,
  ADD COLUMN pm_vishwakarma_verified_by uuid REFERENCES users (id),
  ADD CONSTRAINT ck_providers_pm_vishwakarma
    CHECK ((pm_vishwakarma_verified_at IS NULL) = (pm_vishwakarma_verified_by IS NULL));

CREATE INDEX ix_providers_pm_vishwakarma_by ON providers (pm_vishwakarma_verified_by) WHERE pm_vishwakarma_verified_by IS NOT NULL;
