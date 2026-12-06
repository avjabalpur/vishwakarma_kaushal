-- 0016: platform-wide application settings that admins change at runtime (one value for the whole platform).
-- Settings are defined here (key, type, limits, default); the code has one constant per key in AppSettingKeys.
-- Admins only change values; they never create or delete settings. Every change goes to audit_log
-- (entity_type 'app_setting'). Secrets and startup configuration never belong in this table.

CREATE TABLE app_settings (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  key            text NOT NULL UNIQUE CHECK (key ~ '^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$'),
  group_code     text NOT NULL CHECK (group_code IN ('provider', 'customer', 'booking', 'support', 'platform')),
  value_type     text NOT NULL CHECK (value_type IN ('boolean', 'integer', 'money', 'text')),
  value          jsonb NOT NULL,
  default_value  jsonb NOT NULL,
  min_value      bigint,                       -- integer / money (money in paise)
  max_value      bigint,
  max_length     integer CHECK (max_length BETWEEN 1 AND 2000),   -- text
  is_public      boolean NOT NULL DEFAULT false,                  -- returned by GET /api/v1/settings
  sort_order     smallint NOT NULL DEFAULT 0,
  version        integer NOT NULL DEFAULT 1,                      -- optimistic concurrency
  updated_by     uuid REFERENCES users (id),
  updated_at     timestamptz NOT NULL DEFAULT now(),
  created_at     timestamptz NOT NULL DEFAULT now(),
  CHECK (CASE value_type
           WHEN 'boolean' THEN jsonb_typeof(value) = 'boolean' AND jsonb_typeof(default_value) = 'boolean'
           WHEN 'text'    THEN jsonb_typeof(value) = 'string'  AND jsonb_typeof(default_value) = 'string'
           ELSE                jsonb_typeof(value) = 'number'  AND jsonb_typeof(default_value) = 'number'
         END),
  CHECK (value_type IN ('integer', 'money') OR (min_value IS NULL AND max_value IS NULL)),
  CHECK (value_type = 'text' OR max_length IS NULL),
  CHECK (min_value IS NULL OR max_value IS NULL OR min_value <= max_value)
);
CREATE INDEX ix_app_settings_updated_by ON app_settings (updated_by) WHERE updated_by IS NOT NULL;

CREATE TABLE app_setting_translations (
  setting_id   uuid NOT NULL REFERENCES app_settings (id) ON DELETE CASCADE,
  locale       text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  label        text NOT NULL CHECK (char_length(label) BETWEEN 1 AND 120),
  description  text CHECK (char_length(description) <= 500),
  is_reviewed  boolean NOT NULL DEFAULT false,
  PRIMARY KEY (setting_id, locale)
);

INSERT INTO permissions (code, description) VALUES
  ('settings.view',   'View application settings'),
  ('settings.manage', 'Change application settings')
ON CONFLICT (code) DO NOTHING;

INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'settings.view'),
  ('admin', 'settings.manage')
ON CONFLICT DO NOTHING;

-- Starting settings. Defaults are placeholders (everything off / empty), not business decisions.
WITH s (key, group_code, value_type, value, min_value, max_value, max_length, is_public, sort_order,
        label_en, description_en, label_hi, description_hi) AS (
  VALUES
    ('provider.joining_fee.enabled', 'provider', 'boolean', 'false'::jsonb, NULL::bigint, NULL::bigint, NULL::int, true, 10,
     'Charge a joining fee', 'Professionals pay a one-time fee when they join.',
     'जॉइनिंग शुल्क लें', 'पेशेवर जुड़ते समय एक बार शुल्क देते हैं।'),
    ('provider.joining_fee.amount_paise', 'provider', 'money', '0'::jsonb, 0, 1000000, NULL, true, 20,
     'Joining fee amount', 'One-time amount in rupees. Used only when the joining fee is on.',
     'जॉइनिंग शुल्क राशि', 'एक बार की राशि (रुपये में)। केवल तब लागू जब जॉइनिंग शुल्क चालू हो।'),
    ('provider.welcome_kit.enabled', 'provider', 'boolean', 'false'::jsonb, NULL, NULL, NULL, true, 30,
     'Give a welcome kit', 'Approved professionals receive a welcome kit.',
     'वेलकम किट दें', 'स्वीकृत पेशेवरों को वेलकम किट मिलती है।'),
    ('customer.max_open_requests', 'customer', 'integer', '5'::jsonb, 1, 50, NULL, false, 10,
     'Open requests per customer', 'How many service requests a customer can have open at the same time.',
     'प्रति ग्राहक खुले अनुरोध', 'एक ग्राहक एक साथ कितने सेवा अनुरोध खुले रख सकता है।'),
    ('support.phone', 'support', 'text', '""'::jsonb, NULL, NULL, 20, true, 10,
     'Support phone number', 'Shown to customers and professionals. Leave empty to hide.',
     'सहायता फ़ोन नंबर', 'ग्राहकों और पेशेवरों को दिखाया जाता है। छिपाने के लिए खाली छोड़ें।'),
    ('support.email', 'support', 'text', '""'::jsonb, NULL, NULL, 254, true, 20,
     'Support email', 'Shown to customers and professionals. Leave empty to hide.',
     'सहायता ईमेल', 'ग्राहकों और पेशेवरों को दिखाया जाता है। छिपाने के लिए खाली छोड़ें।')
),
inserted AS (
  INSERT INTO app_settings (key, group_code, value_type, value, default_value, min_value, max_value, max_length, is_public, sort_order)
  SELECT key, group_code, value_type, value, value, min_value, max_value, max_length, is_public, sort_order FROM s
  ON CONFLICT (key) DO NOTHING
  RETURNING id, key
)
INSERT INTO app_setting_translations (setting_id, locale, label, description, is_reviewed)
SELECT i.id, 'en', s.label_en, s.description_en, true FROM inserted i JOIN s ON s.key = i.key
UNION ALL
SELECT i.id, 'hi', s.label_hi, s.description_hi, false FROM inserted i JOIN s ON s.key = i.key;
