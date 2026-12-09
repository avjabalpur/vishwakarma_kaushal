-- 0027: the booking flow (decision 2026-12-09).
-- A customer books one professional's service directly. The price is agreed inside that booking:
--   * fixed price: the listed price is the agreed amount from the start;
--   * every other pricing: the professional sends a quotation in the app (usually during the visit), the customer
--     accepts or declines it, and a revised quotation replaces the previous one until one is accepted.
-- Per-visit services charge the visit charge copied at booking time, waived when the accepted work costs more than the
-- copied waiver amount. The broadcast "service request to all nearby professionals" is not used for now; its tables stay.
-- Steps: requested -> confirmed (or declined) -> in_progress (started) -> completed with the customer's 4-digit code.
-- The tables were empty when this ran.

ALTER TABLE bookings
  ALTER COLUMN location DROP NOT NULL,                                     -- saved addresses may have no GPS point
  ADD COLUMN code text NOT NULL UNIQUE CHECK (code ~ '^[A-HJKMNP-Z2-9]{6}$'), -- reference people read out
  ADD COLUMN region_id uuid NOT NULL REFERENCES regions (id),               -- the live city of the address
  ADD COLUMN address_id uuid REFERENCES addresses (id),                     -- the saved address it was copied from
  -- the professional's price for the service, copied when booked so later changes never alter this booking
  ADD COLUMN pricing_type text NOT NULL CHECK (pricing_type IN
    ('per_visit', 'per_hour', 'per_day', 'fixed', 'per_unit', 'starting_from', 'on_inspection')),
  ADD COLUMN price_min_paise bigint CHECK (price_min_paise >= 0),
  ADD COLUMN price_max_paise bigint CHECK (price_max_paise >= 0),
  ADD COLUMN unit text CHECK (char_length(unit) <= 30),
  ADD COLUMN visit_fee_paise bigint CHECK (visit_fee_paise >= 0),           -- per_visit only
  ADD COLUMN visit_fee_waived_above_paise bigint CHECK (visit_fee_waived_above_paise > 0),
  -- settled at completion: the visit charge actually charged and the total (work + visit charge)
  ADD COLUMN visit_charge_paise bigint CHECK (visit_charge_paise >= 0),
  ADD COLUMN total_paise bigint CHECK (total_paise >= 0),
  -- the customer reads this out when the work is finished; replaced after 5 wrong tries
  ADD COLUMN completion_code text CHECK (completion_code ~ '^[0-9]{4}$'),
  ADD COLUMN completion_attempts integer NOT NULL DEFAULT 0 CHECK (completion_attempts >= 0),
  ADD COLUMN started_at timestamptz,
  ADD COLUMN declined_at timestamptz,
  ADD COLUMN cancelled_at timestamptz,
  ADD CONSTRAINT ck_bookings_visit_fee CHECK (visit_fee_paise IS NULL OR pricing_type = 'per_visit'),
  ADD CONSTRAINT ck_bookings_waiver CHECK (visit_fee_waived_above_paise IS NULL OR visit_fee_paise IS NOT NULL),
  ADD CONSTRAINT ck_bookings_started CHECK (status NOT IN ('in_progress', 'completed') OR started_at IS NOT NULL),
  ADD CONSTRAINT ck_bookings_settled CHECK (status <> 'completed' OR (total_paise IS NOT NULL AND visit_charge_paise IS NOT NULL)),
  ADD CONSTRAINT ck_bookings_code CHECK (status NOT IN ('confirmed', 'in_progress') OR completion_code IS NOT NULL);

CREATE INDEX ix_bookings_region ON bookings (region_id);
CREATE INDEX ix_bookings_address ON bookings (address_id) WHERE address_id IS NOT NULL;
CREATE INDEX ix_bookings_customer_active ON bookings (customer_id) WHERE status IN ('requested', 'confirmed', 'in_progress');

-- Quotations now belong to a booking (or, later, to a service request).
ALTER TABLE quotations
  ALTER COLUMN request_id DROP NOT NULL,
  ALTER COLUMN valid_until DROP NOT NULL,
  ADD COLUMN booking_id uuid REFERENCES bookings (id),
  ADD COLUMN responded_at timestamptz,
  ADD CONSTRAINT ck_quotations_parent CHECK ((request_id IS NULL) <> (booking_id IS NULL)),
  ADD CONSTRAINT ck_quotations_booking_final CHECK (booking_id IS NULL OR quote_type = 'final'),
  ADD CONSTRAINT ck_quotations_responded CHECK (status NOT IN ('accepted', 'declined') OR responded_at IS NOT NULL);

-- one quotation waiting or accepted per booking; a revision withdraws the previous one
CREATE UNIQUE INDEX ux_quotations_booking_live ON quotations (booking_id)
  WHERE booking_id IS NOT NULL AND status IN ('submitted', 'accepted');
CREATE INDEX ix_quotations_booking ON quotations (booking_id, created_at DESC) WHERE booking_id IS NOT NULL;

-- Photos on a booking: the customer's when booking ('request'), the professional's before and after the work.
ALTER TABLE files DROP CONSTRAINT files_purpose_check;
ALTER TABLE files ADD CONSTRAINT files_purpose_check CHECK (purpose IN (
  'identity_document', 'community_evidence', 'work_photo', 'request_photo', 'profile_photo', 'complaint_evidence',
  'booking_photo'));

CREATE TABLE booking_photos (
  booking_id  uuid NOT NULL REFERENCES bookings (id),
  file_id     uuid NOT NULL UNIQUE REFERENCES files (id),
  kind        text NOT NULL CHECK (kind IN ('request', 'before', 'after')),
  created_at  timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (booking_id, file_id)
);

CREATE INDEX ix_booking_photos_booking ON booking_photos (booking_id, kind, created_at);
