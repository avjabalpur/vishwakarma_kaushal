-- 0042: platform commission with a running balance per professional (design: docs/architecture/commission.md,
-- decisions 2026-12-27).
--   * At completion a booking is charged a percentage of its work amount (total without the visit charge, before
--     platform-funded discounts): individual and business rates, a minimum and a maximum, all admin settings. The
--     values used are kept on booking_commissions, so later changes never alter past bookings.
--   * The platform funds welcome offers and referral credit: those discounts are credited to the professional.
--   * provider_ledger is append-only: commission and admin-recorded payouts add to what the professional owes;
--     credits, payments and waivers reduce it. providers.commission_balance_paise is the running sum, updated in the
--     same transaction as each entry.
--   * Each commission is due a number of days after completion. One warning before the oldest unpaid amount falls
--     due; once an amount is overdue the professional gets no new bookings (commission_blocked_at) until paid.
--   * Only bookings completed after this migration are charged.

-- Settings (group provider; not public: professionals read them through their own endpoints).
WITH s (key, value_type, value, min_value, max_value, max_length, sort_order, label_en, description_en, label_hi, description_hi) AS (
  VALUES
    ('commission.rate_individual_bps', 'integer', '500'::jsonb, 0::bigint, 3000::bigint, NULL::integer, 80,
     'Commission for individual professionals (basis points)',
     'Share of the work amount (without the visit charge) of each completed booking. 100 = 1%, 500 = 5%.',
     'व्यक्तिगत पेशेवरों का कमीशन (बेसिस पॉइंट)',
     'हर पूरी हुई बुकिंग की काम की राशि (विज़िट शुल्क के बिना) का हिस्सा। 100 = 1%, 500 = 5%।'),
    ('commission.rate_business_bps', 'integer', '400'::jsonb, 0, 3000, NULL, 81,
     'Commission for business accounts (basis points)',
     'Share of the work amount (without the visit charge) of each completed booking. 100 = 1%, 400 = 4%.',
     'व्यवसाय खातों का कमीशन (बेसिस पॉइंट)',
     'हर पूरी हुई बुकिंग की काम की राशि (विज़िट शुल्क के बिना) का हिस्सा। 100 = 1%, 400 = 4%।'),
    ('commission.min_paise', 'money', '2000'::jsonb, 0, 1000000, NULL, 82,
     'Minimum commission per booking',
     'The least charged on a booking with work (never more than the work amount itself).',
     'हर बुकिंग पर न्यूनतम कमीशन',
     'काम वाली बुकिंग पर लिया जाने वाला सबसे कम कमीशन (काम की राशि से ज़्यादा कभी नहीं)।'),
    ('commission.max_paise', 'money', '200000'::jsonb, 0, 100000000, NULL, 83,
     'Maximum commission per booking', 'The most charged on one booking.',
     'हर बुकिंग पर अधिकतम कमीशन', 'एक बुकिंग पर लिया जाने वाला सबसे ज़्यादा कमीशन।'),
    ('commission.due_days', 'integer', '30'::jsonb, 1, 120, NULL, 84,
     'Days to pay the commission',
     'Each booking''s commission is due this many days after the booking is completed. After that the professional gets no new bookings until it is paid.',
     'कमीशन चुकाने के दिन',
     'हर बुकिंग का कमीशन बुकिंग पूरी होने के इतने दिन बाद देय है। उसके बाद भुगतान होने तक पेशेवर को नई बुकिंग नहीं मिलती।'),
    ('commission.warning_days', 'integer', '7'::jsonb, 1, 30, NULL, 85,
     'Reminder before the due date (days)',
     'The professional gets one reminder this many days before the oldest unpaid commission is due.',
     'देय तारीख से पहले याद दिलाना (दिन)',
     'सबसे पुराने बकाया कमीशन की देय तारीख से इतने दिन पहले पेशेवर को एक बार याद दिलाया जाता है।'),
    ('commission.payment_instructions', 'text', '""'::jsonb, NULL, NULL, 500, 86,
     'How professionals pay the platform',
     'Shown to professionals on their payments page, for example the platform''s UPI ID or bank account.',
     'पेशेवर प्लेटफ़ॉर्म को कैसे भुगतान करें',
     'पेशेवरों को उनके भुगतान पेज पर दिखाया जाता है, जैसे प्लेटफ़ॉर्म की UPI आईडी या बैंक खाता।')
),
inserted AS (
  INSERT INTO app_settings (key, group_code, value_type, value, default_value, min_value, max_value, max_length, is_public, sort_order)
  SELECT key, 'provider', value_type, value, value, min_value, max_value, max_length, false, sort_order FROM s
  ON CONFLICT (key) DO NOTHING
  RETURNING id, key
)
INSERT INTO app_setting_translations (setting_id, locale, label, description, is_reviewed)
SELECT i.id, 'en', s.label_en, s.description_en, true FROM inserted i JOIN s ON s.key = i.key
UNION ALL
SELECT i.id, 'hi', s.label_hi, s.description_hi, false FROM inserted i JOIN s ON s.key = i.key;

-- What was charged on a completed booking: a copy of the rule applied at that moment.
CREATE TABLE booking_commissions (
  booking_id    uuid PRIMARY KEY REFERENCES bookings (id),
  provider_id   uuid NOT NULL REFERENCES providers (id),
  account_type  text NOT NULL CHECK (account_type IN ('individual', 'business')),
  base_paise    bigint NOT NULL CHECK (base_paise > 0),
  rate_bps      integer NOT NULL CHECK (rate_bps BETWEEN 0 AND 3000),
  min_paise     bigint NOT NULL CHECK (min_paise >= 0),
  max_paise     bigint NOT NULL CHECK (max_paise >= 0),
  amount_paise  bigint NOT NULL CHECK (amount_paise >= 0 AND amount_paise <= base_paise),
  due_on        date NOT NULL,
  created_at    timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_booking_commissions_provider ON booking_commissions (provider_id, created_at DESC);

-- Append-only money movements between the platform and a professional. Positive: the professional owes the platform;
-- negative: the platform owes the professional (or the professional paid).
CREATE TABLE provider_ledger (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id   uuid NOT NULL REFERENCES providers (id),
  kind          text NOT NULL CHECK (kind IN ('commission', 'offer_credit', 'referral_credit', 'payment', 'payout',
                                              'waiver', 'adjustment', 'reversal')),
  amount_paise  bigint NOT NULL CHECK (amount_paise <> 0),
  booking_id    uuid REFERENCES bookings (id),
  due_on        date,
  method        text CHECK (method IN ('cash', 'upi', 'bank_transfer', 'other')),
  reference     text CHECK (char_length(reference) <= 100),
  paid_on       date,
  reason        text CHECK (char_length(reason) <= 500),
  reverses_id   uuid REFERENCES provider_ledger (id),
  recorded_by   uuid REFERENCES users (id),          -- NULL: written by the system at completion
  created_at    timestamptz NOT NULL DEFAULT now(),
  CHECK (CASE kind
           WHEN 'commission'      THEN amount_paise > 0 AND booking_id IS NOT NULL AND due_on IS NOT NULL
           WHEN 'offer_credit'    THEN amount_paise < 0 AND booking_id IS NOT NULL
           WHEN 'referral_credit' THEN amount_paise < 0 AND booking_id IS NOT NULL
           WHEN 'payment'         THEN amount_paise < 0 AND method IS NOT NULL AND paid_on IS NOT NULL AND recorded_by IS NOT NULL
           WHEN 'payout'          THEN amount_paise > 0 AND method IS NOT NULL AND paid_on IS NOT NULL AND recorded_by IS NOT NULL
           WHEN 'waiver'          THEN amount_paise < 0 AND reason IS NOT NULL AND recorded_by IS NOT NULL
           WHEN 'adjustment'      THEN reason IS NOT NULL AND recorded_by IS NOT NULL
           ELSE                        reason IS NOT NULL AND recorded_by IS NOT NULL AND reverses_id IS NOT NULL
         END),
  CHECK ((kind = 'commission') = (due_on IS NOT NULL))
);
CREATE INDEX ix_provider_ledger_provider ON provider_ledger (provider_id, created_at DESC);
CREATE INDEX ix_provider_ledger_booking ON provider_ledger (booking_id) WHERE booking_id IS NOT NULL;
CREATE INDEX ix_provider_ledger_recorded_by ON provider_ledger (recorded_by) WHERE recorded_by IS NOT NULL;
CREATE INDEX ix_provider_ledger_reverses ON provider_ledger (reverses_id) WHERE reverses_id IS NOT NULL;
CREATE UNIQUE INDEX ux_provider_ledger_booking_kind ON provider_ledger (booking_id, kind)
  WHERE kind IN ('commission', 'offer_credit', 'referral_credit');
CREATE UNIQUE INDEX ux_provider_ledger_reversal ON provider_ledger (reverses_id) WHERE kind = 'reversal';

-- Running balance, the block and the reminder already sent (one per due date).
ALTER TABLE providers
  ADD COLUMN commission_balance_paise bigint NOT NULL DEFAULT 0,
  ADD COLUMN commission_blocked_at timestamptz,
  ADD COLUMN commission_warned_due_on date;
CREATE INDEX ix_providers_commission_balance ON providers (commission_balance_paise) WHERE commission_balance_paise <> 0;
CREATE INDEX ix_providers_commission_blocked ON providers (commission_blocked_at) WHERE commission_blocked_at IS NOT NULL;

INSERT INTO permissions (code, description) VALUES
  ('commission.view',   'See professionals'' commission balances, ledgers and totals'),
  ('commission.manage', 'Record payments and payouts; waive, adjust or reverse commission entries')
ON CONFLICT (code) DO NOTHING;
INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'commission.view'),
  ('admin', 'commission.manage')
ON CONFLICT DO NOTHING;
