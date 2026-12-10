-- 0030: booking times and a busy professional (decision 2026-12-10).
--   * The day has six 2-hour slots: 08-10, 10-12, 12-14, 14-16, 16-18, 18-20 (replacing morning/afternoon/evening/
--     flexible). The customer ticks every slot that suits them (preferred_slots); the professional confirms one of
--     them (time_slot, set once confirmed).
--   * Each professional takes up to slot_capacity confirmed jobs in one slot (default 1). Full slots, blocked dates
--     (leave, festivals) and past slots cannot be requested. Multi-day jobs do not block slots; the professional is
--     warned instead.
--   * A request must be answered by respond_by: booking.response_hours after booking, but no later than the start of
--     the last preferred slot. Unanswered requests become 'expired' (background job) and both sides are notified.
--   * The professional can suggest another date and slot (booking_time_proposals), on a request instead of accepting
--     it, or on a confirmed booking to reschedule. The customer accepts or declines; one proposal waits at a time.

-- Slots ------------------------------------------------------------------------------------------------------------
ALTER TABLE bookings
  DROP CONSTRAINT bookings_time_slot_check,
  DROP CONSTRAINT bookings_status_check,
  ALTER COLUMN time_slot DROP NOT NULL,
  ADD COLUMN preferred_slots text[],
  ADD COLUMN respond_by timestamptz,
  ADD COLUMN expired_at timestamptz;

UPDATE bookings SET preferred_slots = CASE time_slot
    WHEN 'morning'   THEN ARRAY['08-10', '10-12']
    WHEN 'afternoon' THEN ARRAY['12-14', '14-16']
    WHEN 'evening'   THEN ARRAY['16-18', '18-20']
    ELSE ARRAY['08-10', '10-12', '12-14', '14-16', '16-18', '18-20']
  END;
UPDATE bookings SET time_slot = CASE WHEN status IN ('confirmed', 'in_progress', 'completed') THEN preferred_slots[1] END;
-- requests waiting now get a fresh deadline rather than expiring the moment this runs
UPDATE bookings SET respond_by = now() + interval '6 hours' WHERE status = 'requested';

ALTER TABLE bookings
  ALTER COLUMN preferred_slots SET NOT NULL,
  ADD CONSTRAINT ck_bookings_preferred_slots CHECK (
    cardinality(preferred_slots) BETWEEN 1 AND 6
    AND preferred_slots <@ ARRAY['08-10', '10-12', '12-14', '14-16', '16-18', '18-20']),
  ADD CONSTRAINT ck_bookings_time_slot CHECK (time_slot IN ('08-10', '10-12', '12-14', '14-16', '16-18', '18-20')),
  ADD CONSTRAINT ck_bookings_time_slot_set CHECK (status NOT IN ('confirmed', 'in_progress', 'completed') OR time_slot IS NOT NULL),
  ADD CONSTRAINT bookings_status_check CHECK (status IN (
    'requested', 'confirmed', 'in_progress', 'completed', 'cancelled', 'declined', 'expired')),
  ADD CONSTRAINT ck_bookings_respond_by CHECK (status <> 'requested' OR respond_by IS NOT NULL),
  ADD CONSTRAINT ck_bookings_expired CHECK (status <> 'expired' OR expired_at IS NOT NULL);

-- the expiry job: requests past their deadline
CREATE INDEX ix_bookings_respond_by ON bookings (respond_by) WHERE status = 'requested';
-- capacity: confirmed jobs of a professional in one slot
CREATE INDEX ix_bookings_provider_slot ON bookings (provider_id, scheduled_date, time_slot)
  WHERE status IN ('confirmed', 'in_progress');

-- The expiry job changes status without a person: actor_user_id is null for system changes.
ALTER TABLE booking_events ALTER COLUMN actor_user_id DROP NOT NULL;

-- Capacity and blocked dates ---------------------------------------------------------------------------------------
ALTER TABLE providers
  ADD COLUMN slot_capacity smallint NOT NULL DEFAULT 1 CHECK (slot_capacity BETWEEN 1 AND 10);

CREATE TABLE provider_blocked_dates (
  provider_id   uuid NOT NULL REFERENCES providers (id),
  blocked_date  date NOT NULL,
  note          text CHECK (char_length(note) <= 200),
  created_at    timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (provider_id, blocked_date)
);

-- Suggested times ---------------------------------------------------------------------------------------------------
CREATE TABLE booking_time_proposals (
  id                uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id        uuid NOT NULL REFERENCES bookings (id),
  proposed_by       uuid NOT NULL REFERENCES users (id),
  scheduled_date    date NOT NULL,
  time_slot         text NOT NULL CHECK (time_slot IN ('08-10', '10-12', '12-14', '14-16', '16-18', '18-20')),
  note              text CHECK (char_length(note) <= 500),
  -- submitted: waiting for the customer; withdrawn: replaced, or the booking moved on
  status            text NOT NULL DEFAULT 'submitted' CHECK (status IN ('submitted', 'accepted', 'declined', 'withdrawn')),
  responded_at      timestamptz,
  created_at        timestamptz NOT NULL DEFAULT now(),
  CHECK (status NOT IN ('accepted', 'declined') OR responded_at IS NOT NULL)
);

CREATE UNIQUE INDEX ux_booking_time_proposals_waiting ON booking_time_proposals (booking_id) WHERE status = 'submitted';
CREATE INDEX ix_booking_time_proposals_booking ON booking_time_proposals (booking_id, created_at);
CREATE INDEX ix_booking_time_proposals_proposed_by ON booking_time_proposals (proposed_by);

-- Response time setting ---------------------------------------------------------------------------------------------
WITH inserted AS (
  INSERT INTO app_settings (key, group_code, value_type, value, default_value, min_value, max_value, is_public, sort_order)
  VALUES ('booking.response_hours', 'booking', 'integer', '6', '6', 1, 48, true, 20)
  ON CONFLICT (key) DO NOTHING
  RETURNING id
)
INSERT INTO app_setting_translations (setting_id, locale, label, description, is_reviewed)
SELECT id, 'en', 'Hours to answer a booking',
       'A professional has this many hours to accept a booking request (never past the start of the last time the customer chose). Unanswered requests expire.', true
FROM inserted
UNION ALL
SELECT id, 'hi', 'बुकिंग का जवाब देने के घंटे',
       'पेशेवर के पास बुकिंग अनुरोध स्वीकार करने के लिए इतने घंटे होते हैं (ग्राहक के चुने आखिरी समय की शुरुआत से पहले तक)। बिना जवाब वाले अनुरोध समाप्त हो जाते हैं।', false
FROM inserted;
