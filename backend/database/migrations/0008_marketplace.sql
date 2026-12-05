-- 0008: marketplace (service requests, quotations, bookings, reviews, complaints).

CREATE TABLE service_requests (
  id                   uuid PRIMARY KEY DEFAULT uuidv7(),
  customer_id          uuid NOT NULL REFERENCES users (id),
  category_id          uuid NOT NULL REFERENCES categories (id),
  target_provider_id   uuid REFERENCES providers (id),
  title                text NOT NULL CHECK (char_length(title) BETWEEN 3 AND 120),
  description          text NOT NULL CHECK (char_length(description) BETWEEN 1 AND 2000),
  address_line         text NOT NULL CHECK (char_length(address_line) BETWEEN 1 AND 400),
  locality             text CHECK (char_length(locality) <= 120),
  city                 text NOT NULL CHECK (char_length(city) BETWEEN 1 AND 80),
  pincode              text NOT NULL CHECK (pincode ~ '^[1-9][0-9]{5}$'),
  location             geography(Point, 4326) NOT NULL,
  preferred_date       date,
  preferred_time_slot  text NOT NULL DEFAULT 'flexible'
                         CHECK (preferred_time_slot IN ('morning', 'afternoon', 'evening', 'flexible')),
  status               text NOT NULL DEFAULT 'open'
                         CHECK (status IN ('open', 'quoted', 'booked', 'cancelled', 'expired')),
  expires_at           timestamptz NOT NULL,
  cancelled_reason     text,
  version              integer NOT NULL DEFAULT 1,
  created_at           timestamptz NOT NULL DEFAULT now(),
  updated_at           timestamptz NOT NULL DEFAULT now(),
  CHECK (status <> 'cancelled' OR cancelled_reason IS NOT NULL)
);
CREATE INDEX ix_requests_customer ON service_requests (customer_id, created_at DESC);
CREATE INDEX ix_requests_open_location ON service_requests USING gist (location)
  WHERE status IN ('open', 'quoted') AND target_provider_id IS NULL;
CREATE INDEX ix_requests_open_category ON service_requests (category_id, created_at DESC)
  WHERE status IN ('open', 'quoted');
CREATE INDEX ix_requests_target ON service_requests (target_provider_id, created_at DESC)
  WHERE target_provider_id IS NOT NULL;
CREATE INDEX ix_requests_expiry ON service_requests (expires_at) WHERE status IN ('open', 'quoted');
CREATE TRIGGER trg_service_requests_updated_at BEFORE UPDATE ON service_requests
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE request_photos (
  request_id  uuid NOT NULL REFERENCES service_requests (id),
  file_id     uuid NOT NULL UNIQUE REFERENCES files (id),
  sort_order  integer NOT NULL DEFAULT 0,
  PRIMARY KEY (request_id, file_id)
);

CREATE TABLE quotations (
  id                 uuid PRIMARY KEY DEFAULT uuidv7(),
  request_id         uuid NOT NULL REFERENCES service_requests (id),
  provider_id        uuid NOT NULL REFERENCES providers (id),
  quote_type         text NOT NULL CHECK (quote_type IN ('final', 'inspection_visit')),
  amount_paise       bigint NOT NULL CHECK (amount_paise >= 0),
  includes_material  boolean NOT NULL DEFAULT false,
  notes              text CHECK (char_length(notes) <= 1000),
  valid_until        timestamptz NOT NULL,
  status             text NOT NULL DEFAULT 'submitted'
                       CHECK (status IN ('submitted', 'withdrawn', 'accepted', 'declined', 'expired')),
  created_at         timestamptz NOT NULL DEFAULT now(),
  updated_at         timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX ux_quotations_one_live ON quotations (request_id, provider_id)
  WHERE status IN ('submitted', 'accepted');
CREATE UNIQUE INDEX ux_quotations_one_accepted ON quotations (request_id) WHERE status = 'accepted';
CREATE INDEX ix_quotations_request ON quotations (request_id, created_at);
CREATE INDEX ix_quotations_provider ON quotations (provider_id, created_at DESC);
CREATE TRIGGER trg_quotations_updated_at BEFORE UPDATE ON quotations
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE bookings (
  id                   uuid PRIMARY KEY DEFAULT uuidv7(),
  customer_id          uuid NOT NULL REFERENCES users (id),
  provider_id          uuid NOT NULL REFERENCES providers (id),
  category_id          uuid NOT NULL REFERENCES categories (id),
  request_id           uuid REFERENCES service_requests (id),
  quotation_id         uuid UNIQUE REFERENCES quotations (id),
  provider_service_id  uuid REFERENCES provider_services (id),
  address_line         text NOT NULL CHECK (char_length(address_line) BETWEEN 1 AND 400),
  locality             text CHECK (char_length(locality) <= 120),
  city                 text NOT NULL CHECK (char_length(city) BETWEEN 1 AND 80),
  pincode              text NOT NULL CHECK (pincode ~ '^[1-9][0-9]{5}$'),
  location             geography(Point, 4326) NOT NULL,
  scheduled_date       date NOT NULL,
  time_slot            text NOT NULL CHECK (time_slot IN ('morning', 'afternoon', 'evening', 'flexible')),
  agreed_amount_paise  bigint CHECK (agreed_amount_paise >= 0),
  customer_note        text CHECK (char_length(customer_note) <= 1000),
  status               text NOT NULL DEFAULT 'requested' CHECK (status IN (
                         'requested', 'confirmed', 'in_progress', 'completed', 'cancelled', 'declined')),
  cancelled_by         text CHECK (cancelled_by IN ('customer', 'provider', 'admin')),
  cancellation_reason  text,
  confirmed_at         timestamptz,
  completed_at         timestamptz,
  version              integer NOT NULL DEFAULT 1,
  created_at           timestamptz NOT NULL DEFAULT now(),
  updated_at           timestamptz NOT NULL DEFAULT now(),
  CHECK (quotation_id IS NOT NULL OR provider_service_id IS NOT NULL),
  CHECK (status <> 'cancelled' OR (cancelled_by IS NOT NULL AND cancellation_reason IS NOT NULL)),
  CHECK (status NOT IN ('confirmed', 'in_progress', 'completed') OR confirmed_at IS NOT NULL),
  CHECK (status <> 'completed' OR completed_at IS NOT NULL)
);
CREATE INDEX ix_bookings_customer ON bookings (customer_id, scheduled_date DESC);
CREATE INDEX ix_bookings_provider ON bookings (provider_id, scheduled_date DESC);
CREATE INDEX ix_bookings_provider_active ON bookings (provider_id, scheduled_date)
  WHERE status IN ('requested', 'confirmed', 'in_progress');
CREATE INDEX ix_bookings_category ON bookings (category_id);
CREATE INDEX ix_bookings_request ON bookings (request_id) WHERE request_id IS NOT NULL;
CREATE INDEX ix_bookings_provider_service ON bookings (provider_service_id) WHERE provider_service_id IS NOT NULL;
CREATE TRIGGER trg_bookings_updated_at BEFORE UPDATE ON bookings
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE booking_events (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id     uuid NOT NULL REFERENCES bookings (id),
  from_status    text,
  to_status      text NOT NULL,
  actor_user_id  uuid NOT NULL REFERENCES users (id),
  note           text,
  created_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_booking_events_booking ON booking_events (booking_id, created_at);
CREATE INDEX ix_booking_events_actor ON booking_events (actor_user_id);

CREATE TABLE reviews (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id     uuid NOT NULL UNIQUE REFERENCES bookings (id),
  customer_id    uuid NOT NULL REFERENCES users (id),
  provider_id    uuid NOT NULL REFERENCES providers (id),
  rating         smallint NOT NULL CHECK (rating BETWEEN 1 AND 5),
  comment        text CHECK (char_length(comment) <= 1000),
  status         text NOT NULL DEFAULT 'published' CHECK (status IN ('published', 'hidden')),
  hidden_reason  text,
  created_at     timestamptz NOT NULL DEFAULT now(),
  updated_at     timestamptz NOT NULL DEFAULT now(),
  CHECK (status <> 'hidden' OR hidden_reason IS NOT NULL)
);
CREATE INDEX ix_reviews_provider ON reviews (provider_id, created_at DESC) WHERE status = 'published';
CREATE INDEX ix_reviews_customer ON reviews (customer_id);
CREATE TRIGGER trg_reviews_updated_at BEFORE UPDATE ON reviews
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE complaints (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id       uuid NOT NULL REFERENCES bookings (id),
  raised_by        uuid NOT NULL REFERENCES users (id),
  reason           text NOT NULL CHECK (reason IN (
                     'no_show', 'poor_quality', 'overcharging', 'behaviour', 'safety', 'other')),
  description      text NOT NULL CHECK (char_length(description) BETWEEN 1 AND 2000),
  status           text NOT NULL DEFAULT 'open' CHECK (status IN ('open', 'in_review', 'resolved', 'rejected')),
  assigned_to      uuid REFERENCES users (id),
  resolution_note  text,
  resolved_by      uuid REFERENCES users (id),
  resolved_at      timestamptz,
  created_at       timestamptz NOT NULL DEFAULT now(),
  updated_at       timestamptz NOT NULL DEFAULT now(),
  CHECK (status NOT IN ('resolved', 'rejected') OR (resolved_by IS NOT NULL AND resolved_at IS NOT NULL))
);
CREATE INDEX ix_complaints_queue ON complaints (created_at) WHERE status IN ('open', 'in_review');
CREATE INDEX ix_complaints_booking ON complaints (booking_id);
CREATE INDEX ix_complaints_raised_by ON complaints (raised_by);
CREATE INDEX ix_complaints_assigned_to ON complaints (assigned_to) WHERE assigned_to IS NOT NULL;
CREATE TRIGGER trg_complaints_updated_at BEFORE UPDATE ON complaints
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();
