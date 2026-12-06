-- 0018: admin tools for professionals (decision 2026-12-06).
--   * joining fee and welcome kit records, kept by admins (payments are recorded by hand until a gateway exists)
--   * setting: joining fee must be received before approval (internal, off by default)
--   * evidence types can be locked against changes from the admin UI (the full Aadhaar card stays required)
--   * permissions for the new admin screens

CREATE TABLE provider_joining_fees (
  provider_id  uuid PRIMARY KEY REFERENCES providers (id),
  status       text NOT NULL CHECK (status IN ('received', 'waived')),
  amount_paise bigint CHECK (amount_paise BETWEEN 0 AND 100000000),
  method       text CHECK (method IN ('cash', 'upi', 'bank_transfer', 'cheque', 'other')),
  reference    text CHECK (char_length(reference) <= 100),          -- e.g. UPI transaction id
  received_on  date,
  note         text CHECK (char_length(note) <= 500),
  recorded_by  uuid NOT NULL REFERENCES users (id),
  recorded_at  timestamptz NOT NULL DEFAULT now(),
  CHECK (status <> 'received' OR (amount_paise IS NOT NULL AND method IS NOT NULL AND received_on IS NOT NULL))
);
CREATE INDEX ix_provider_joining_fees_recorded_by ON provider_joining_fees (recorded_by);

CREATE TABLE provider_welcome_kits (
  provider_id   uuid PRIMARY KEY REFERENCES providers (id),
  status        text NOT NULL CHECK (status IN ('sent', 'delivered')),
  sent_on       date NOT NULL,
  delivered_on  date CHECK (delivered_on IS NULL OR delivered_on >= sent_on),
  note          text CHECK (char_length(note) <= 500),
  updated_by    uuid NOT NULL REFERENCES users (id),
  updated_at    timestamptz NOT NULL DEFAULT now(),
  CHECK (status <> 'delivered' OR delivered_on IS NOT NULL)
);
CREATE INDEX ix_provider_welcome_kits_updated_by ON provider_welcome_kits (updated_by);

-- Admin lists filter professionals by status and city.
CREATE INDEX IF NOT EXISTS ix_providers_status ON providers (status, created_at DESC) WHERE deleted_at IS NULL;

ALTER TABLE evidence_types ADD COLUMN is_locked boolean NOT NULL DEFAULT false;
UPDATE evidence_types SET is_locked = true, is_required = true, is_active = true WHERE code = 'aadhaar_card';
ALTER TABLE evidence_types ADD CONSTRAINT ck_evidence_types_locked CHECK (NOT is_locked OR (is_required AND is_active));

INSERT INTO permissions (code, description) VALUES
  ('providers.manage', 'Record joining fees and welcome kits'),
  ('verification.types.manage', 'Manage verification document types')
ON CONFLICT (code) DO NOTHING;

INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'providers.manage'),
  ('admin', 'verification.types.manage')
ON CONFLICT DO NOTHING;

WITH inserted AS (
  INSERT INTO app_settings (key, group_code, value_type, value, default_value, is_public, sort_order)
  VALUES ('provider.joining_fee.required_before_approval', 'provider', 'boolean', 'false', 'false', false, 25)
  ON CONFLICT (key) DO NOTHING
  RETURNING id
)
INSERT INTO app_setting_translations (setting_id, locale, label, description, is_reviewed)
SELECT id, 'en', 'Fee must be received before approval',
       'When the joining fee is on, an application can only be approved after the fee is recorded as received or waived.', true
FROM inserted
UNION ALL
SELECT id, 'hi', 'स्वीकृति से पहले शुल्क ज़रूरी',
       'जॉइनिंग शुल्क चालू होने पर, शुल्क प्राप्त या माफ़ दर्ज होने के बाद ही आवेदन स्वीकृत किया जा सकता है।', false
FROM inserted;
