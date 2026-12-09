-- 0023: a professional's own visit charge, and when it is waived.
--   visit_fee_paise               NULL: no visit charge (the visit is free)
--   visit_fee_waived_above_paise  NULL: the visit charge always applies. Otherwise it is not charged when the customer
--                                 books the work in the same visit and the work costs more than this amount.
-- Bookings will copy both values when they are made, so a later change never alters an existing booking.

ALTER TABLE providers
  ADD COLUMN visit_fee_paise bigint CHECK (visit_fee_paise > 0),
  ADD COLUMN visit_fee_waived_above_paise bigint CHECK (visit_fee_waived_above_paise > 0),
  ADD CONSTRAINT ck_providers_visit_fee_waiver CHECK (visit_fee_waived_above_paise IS NULL OR visit_fee_paise IS NOT NULL);
