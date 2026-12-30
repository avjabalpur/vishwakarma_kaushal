-- 0039: one visit charge per professional (decision 2026-12-25, docs/architecture/business-accounts.md §10). The charge
-- pays for the trip (distance and time), so it no longer depends on the service. It applies to every booking: not
-- charged when the work booked in the same visit costs more than the professional's amount; charged on its own when
-- the customer books no work. Replaces the per-service "per visit" price from 0024.
--   providers.visit_fee_paise               NULL: free visit
--   providers.visit_fee_waived_above_paise  NULL: the visit charge always applies
-- Bookings keep copying both values when they are made, so existing bookings never change.

ALTER TABLE providers
  ADD COLUMN visit_fee_paise bigint CHECK (visit_fee_paise > 0),
  ADD COLUMN visit_fee_waived_above_paise bigint CHECK (visit_fee_waived_above_paise > 0),
  ADD CONSTRAINT ck_providers_visit_fee_waiver CHECK (visit_fee_waived_above_paise IS NULL OR visit_fee_paise IS NOT NULL);

-- The professional's visit charge: the most common of their active per-visit prices; the waiver likewise.
UPDATE providers p SET visit_fee_paise = v.fee
FROM (SELECT provider_id, mode() WITHIN GROUP (ORDER BY price_min_paise) AS fee
      FROM provider_services WHERE pricing_type = 'per_visit' AND is_active AND price_min_paise > 0
      GROUP BY provider_id) v
WHERE v.provider_id = p.id;

UPDATE providers p SET visit_fee_waived_above_paise = w.amount
FROM (SELECT provider_id, mode() WITHIN GROUP (ORDER BY visit_fee_waived_above_paise) AS amount
      FROM provider_services WHERE pricing_type = 'per_visit' AND is_active AND visit_fee_waived_above_paise IS NOT NULL
      GROUP BY provider_id) w
WHERE w.provider_id = p.id AND p.visit_fee_paise IS NOT NULL;

-- Ask each professional whose prices changed to check them.
INSERT INTO notifications (user_id, type, data)
SELECT DISTINCT p.user_id, 'provider.visit_fee_moved', '{}'::jsonb
FROM providers p JOIN provider_services ps ON ps.provider_id = p.id AND ps.pricing_type = 'per_visit';

-- Per-visit services become "on inspection": the work is priced after seeing it; the visit charge is the professional's.
ALTER TABLE provider_services DROP CONSTRAINT ck_provider_services_visit_fee_waiver;
UPDATE provider_services SET pricing_type = 'on_inspection', price_min_paise = NULL, price_max_paise = NULL
WHERE pricing_type = 'per_visit';
ALTER TABLE provider_services
  DROP COLUMN visit_fee_waived_above_paise,
  ADD CONSTRAINT ck_provider_services_no_per_visit CHECK (pricing_type <> 'per_visit');

-- Any booking may now carry a visit charge (old bookings keep pricing_type 'per_visit').
ALTER TABLE bookings DROP CONSTRAINT ck_bookings_visit_fee;
