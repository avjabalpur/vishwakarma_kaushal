-- 0028: jobs that take more than one day (decision 2026-12-09). One booking stays "in_progress" across visits; it gets:
--   * an expected finish date, given with the main quotation and changed later only with a reason (an update row);
--   * work updates: a note, an optional next visit date and up to 3 photos, so the customer can follow the work;
--   * extra-work quotations after the main price is agreed; each accepted one is added to the agreed amount. There is
--     no other way to change the price after acceptance;
--   * part payments (advance, instalments, final) recorded by the professional and confirmed or disputed by the
--     customer. Money still changes hands outside the app; this is the record for the receipt and complaints.

ALTER TABLE bookings ADD COLUMN expected_finish_date date;

CREATE INDEX ix_bookings_provider_finish ON bookings (provider_id, expected_finish_date)
  WHERE status IN ('confirmed', 'in_progress') AND expected_finish_date IS NOT NULL;

ALTER TABLE quotations
  ADD COLUMN kind text NOT NULL DEFAULT 'main' CHECK (kind IN ('main', 'extra')),
  ADD COLUMN expected_finish_date date,
  ADD CONSTRAINT ck_quotations_finish_date CHECK (expected_finish_date IS NULL OR kind = 'main');

-- Was: one waiting-or-accepted quotation per booking. Now: one waiting at a time, and one accepted main price;
-- accepted extras can be many.
DROP INDEX ux_quotations_booking_live;
CREATE UNIQUE INDEX ux_quotations_booking_waiting ON quotations (booking_id)
  WHERE booking_id IS NOT NULL AND status = 'submitted';
CREATE UNIQUE INDEX ux_quotations_booking_main_accepted ON quotations (booking_id)
  WHERE booking_id IS NOT NULL AND status = 'accepted' AND kind = 'main';

CREATE TABLE booking_updates (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id       uuid NOT NULL REFERENCES bookings (id),
  author_user_id   uuid NOT NULL REFERENCES users (id),
  kind             text NOT NULL CHECK (kind IN ('progress', 'finish_date')),
  note             text NOT NULL CHECK (char_length(note) BETWEEN 1 AND 1000),
  next_visit_date  date,
  new_finish_date  date,
  created_at       timestamptz NOT NULL DEFAULT now(),
  CHECK (kind <> 'finish_date' OR new_finish_date IS NOT NULL)
);

CREATE INDEX ix_booking_updates_booking ON booking_updates (booking_id, created_at);
CREATE INDEX ix_booking_updates_author ON booking_updates (author_user_id);

-- Progress photos belong to an update.
ALTER TABLE booking_photos
  ADD COLUMN update_id uuid REFERENCES booking_updates (id),
  DROP CONSTRAINT booking_photos_kind_check,
  ADD CONSTRAINT booking_photos_kind_check CHECK (kind IN ('request', 'before', 'after', 'progress')),
  ADD CONSTRAINT ck_booking_photos_update CHECK ((kind = 'progress') = (update_id IS NOT NULL));

CREATE INDEX ix_booking_photos_update ON booking_photos (update_id) WHERE update_id IS NOT NULL;

CREATE TABLE booking_payments (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id     uuid NOT NULL REFERENCES bookings (id),
  amount_paise   bigint NOT NULL CHECK (amount_paise > 0),
  method         text NOT NULL CHECK (method IN ('cash', 'upi', 'bank_transfer', 'other')),
  note           text CHECK (char_length(note) <= 300),
  recorded_by    uuid NOT NULL REFERENCES users (id),
  status         text NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'confirmed', 'disputed')),
  responded_at   timestamptz,
  created_at     timestamptz NOT NULL DEFAULT now(),
  CHECK ((status = 'pending') = (responded_at IS NULL))
);

CREATE INDEX ix_booking_payments_booking ON booking_payments (booking_id, created_at);
CREATE INDEX ix_booking_payments_recorded_by ON booking_payments (recorded_by);
