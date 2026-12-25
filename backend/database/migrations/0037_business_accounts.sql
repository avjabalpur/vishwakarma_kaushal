-- 0037: business accounts (decision 2026-12-25, docs/architecture/business-accounts.md).
-- A company with a team registers once as a provider with account_type 'business'. The owner is verified like any
-- professional; workers have no accounts. The business declares a team size band (its fee per band is an admin
-- setting; nothing is collected yet). For each booking the business names the worker it will send; the customer
-- confirms or asks for someone else, and the work starts only with the customer's 4-digit start code.

ALTER TABLE providers
  ADD COLUMN account_type text NOT NULL DEFAULT 'individual' CHECK (account_type IN ('individual', 'business')),
  ADD COLUMN team_size_band text CHECK (team_size_band IN ('1_10', '11_25', '26_50', '51_100', '100_plus')),
  ADD COLUMN business_terms_accepted_at timestamptz,
  ADD CONSTRAINT ck_providers_business CHECK (
    account_type = 'individual'
    OR (team_size_band IS NOT NULL AND business_name IS NOT NULL AND business_terms_accepted_at IS NOT NULL)),
  ADD CONSTRAINT ck_providers_individual CHECK (account_type = 'business' OR team_size_band IS NULL);

-- The worker a business sends to a booking. One live row (pending or confirmed) per booking; the rest is history.
CREATE TABLE booking_workers (
  id                uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id        uuid NOT NULL REFERENCES bookings (id),
  worker_name       text NOT NULL CHECK (char_length(worker_name) BETWEEN 2 AND 100),
  worker_phone_e164 text NOT NULL CHECK (worker_phone_e164 ~ '^\+[1-9][0-9]{7,14}$'),
  status            text NOT NULL DEFAULT 'pending'
                      CHECK (status IN ('pending', 'confirmed', 'change_requested', 'replaced')),
  customer_note     text CHECK (char_length(customer_note) <= 300),
  assigned_by       uuid NOT NULL REFERENCES users (id),
  created_at        timestamptz NOT NULL DEFAULT now(),
  responded_at      timestamptz,
  CHECK (status <> 'pending' OR responded_at IS NULL),
  CHECK (status NOT IN ('confirmed', 'change_requested') OR responded_at IS NOT NULL)
);
CREATE UNIQUE INDEX ux_booking_workers_live ON booking_workers (booking_id) WHERE status IN ('pending', 'confirmed');
CREATE INDEX ix_booking_workers_booking ON booking_workers (booking_id, created_at);
CREATE INDEX ix_booking_workers_assigned_by ON booking_workers (assigned_by);

-- Business bookings only: the code the customer gives the worker at the door, from confirmation until the start.
ALTER TABLE bookings
  ADD COLUMN start_code text CHECK (start_code ~ '^[0-9]{4}$'),
  ADD COLUMN start_attempts integer NOT NULL DEFAULT 0 CHECK (start_attempts >= 0);

-- Optional business documents (admins can make them required; the rule is data).
ALTER TABLE evidence_types DROP CONSTRAINT evidence_types_category_check;
ALTER TABLE evidence_types ADD CONSTRAINT evidence_types_category_check
  CHECK (category IN ('identity', 'community', 'skill', 'business'));

INSERT INTO evidence_types (code, category, is_required, sort_order) VALUES
  ('gst_certificate', 'business', false, 100),
  ('udyam_certificate', 'business', false, 110),
  ('shop_licence', 'business', false, 120)
ON CONFLICT (code) DO NOTHING;

INSERT INTO evidence_type_translations (evidence_type_id, locale, name, is_reviewed)
SELECT e.id, v.locale, v.name, v.is_reviewed FROM evidence_types e JOIN (VALUES
  ('gst_certificate', 'en', 'GST registration certificate (businesses)', true),
  ('gst_certificate', 'hi', 'जीएसटी पंजीकरण प्रमाणपत्र (व्यवसाय)', false),
  ('udyam_certificate', 'en', 'Udyam registration certificate (businesses)', true),
  ('udyam_certificate', 'hi', 'उद्यम पंजीकरण प्रमाणपत्र (व्यवसाय)', false),
  ('shop_licence', 'en', 'Shop and establishment licence (businesses)', true),
  ('shop_licence', 'hi', 'दुकान और स्थापना लाइसेंस (व्यवसाय)', false)
) AS v(code, locale, name, is_reviewed) ON v.code = e.code
ON CONFLICT DO NOTHING;

-- Business fee per team size band. Shown to businesses only; payments are not collected in the app yet.
WITH s (key, value_type, value, min_value, max_value, sort_order, label_en, description_en, label_hi, description_hi) AS (
  VALUES
    ('provider.business_fee.band_1_10_paise', 'money', '0'::jsonb, 0::bigint, 10000000::bigint, 60,
     'Business fee: 1–10 people', 'Shown to businesses with this team size. Payments are not collected in the app yet.',
     'व्यवसाय शुल्क: 1–10 लोग', 'इस टीम आकार वाले व्यवसायों को दिखाया जाता है। अभी ऐप में भुगतान नहीं लिया जाता।'),
    ('provider.business_fee.band_11_25_paise', 'money', '0'::jsonb, 0, 10000000, 61,
     'Business fee: 11–25 people', 'Shown to businesses with this team size. Payments are not collected in the app yet.',
     'व्यवसाय शुल्क: 11–25 लोग', 'इस टीम आकार वाले व्यवसायों को दिखाया जाता है। अभी ऐप में भुगतान नहीं लिया जाता।'),
    ('provider.business_fee.band_26_50_paise', 'money', '0'::jsonb, 0, 10000000, 62,
     'Business fee: 26–50 people', 'Shown to businesses with this team size. Payments are not collected in the app yet.',
     'व्यवसाय शुल्क: 26–50 लोग', 'इस टीम आकार वाले व्यवसायों को दिखाया जाता है। अभी ऐप में भुगतान नहीं लिया जाता।'),
    ('provider.business_fee.band_51_100_paise', 'money', '0'::jsonb, 0, 10000000, 63,
     'Business fee: 51–100 people', 'Shown to businesses with this team size. Payments are not collected in the app yet.',
     'व्यवसाय शुल्क: 51–100 लोग', 'इस टीम आकार वाले व्यवसायों को दिखाया जाता है। अभी ऐप में भुगतान नहीं लिया जाता।'),
    ('provider.business_fee.band_100_plus_paise', 'money', '0'::jsonb, 0, 10000000, 64,
     'Business fee: more than 100 people', 'Shown to businesses with this team size. Payments are not collected in the app yet.',
     'व्यवसाय शुल्क: 100 से अधिक लोग', 'इस टीम आकार वाले व्यवसायों को दिखाया जाता है। अभी ऐप में भुगतान नहीं लिया जाता।')
),
inserted AS (
  INSERT INTO app_settings (key, group_code, value_type, value, default_value, min_value, max_value, is_public, sort_order)
  SELECT key, 'provider', value_type, value, value, min_value, max_value, true, sort_order FROM s
  ON CONFLICT (key) DO NOTHING
  RETURNING id, key
)
INSERT INTO app_setting_translations (setting_id, locale, label, description, is_reviewed)
SELECT i.id, 'en', s.label_en, s.description_en, true FROM inserted i JOIN s ON s.key = i.key
UNION ALL
SELECT i.id, 'hi', s.label_hi, s.description_hi, false FROM inserted i JOIN s ON s.key = i.key;
