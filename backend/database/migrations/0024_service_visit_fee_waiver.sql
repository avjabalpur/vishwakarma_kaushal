-- 0024: the visit charge is set per service, through the "per_visit" price, so the waiver belongs there too.
--   provider_services.visit_fee_waived_above_paise  NULL: the visit charge always applies. Otherwise it is not charged
--                                                   when the customer books the work in the same visit and the work
--                                                   costs more than this amount. Only for per_visit services.
-- Replaces the provider-wide visit charge from 0023, which was never used by any booking.
-- Bookings will copy the value when they are made, so a later change never alters an existing booking.

ALTER TABLE providers
  DROP CONSTRAINT ck_providers_visit_fee_waiver,
  DROP COLUMN visit_fee_waived_above_paise,
  DROP COLUMN visit_fee_paise;

ALTER TABLE provider_services
  ADD COLUMN visit_fee_waived_above_paise bigint CHECK (visit_fee_waived_above_paise > 0),
  ADD CONSTRAINT ck_provider_services_visit_fee_waiver
    CHECK (visit_fee_waived_above_paise IS NULL OR pricing_type = 'per_visit');
