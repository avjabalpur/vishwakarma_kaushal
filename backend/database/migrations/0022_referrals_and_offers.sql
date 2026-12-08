-- 0022: referral codes, referral rewards and welcome offers (decision 2026-12-08).
-- The platform pays every discount and reward. Until a payment gateway exists, admins settle cash rewards by hand
-- (like joining fees). Customers get booking credit, never cash. Professionals get a cash reward or, when they are
-- the new professional, a joining-fee waiver.
-- A reward is earned when the referral qualifies: the new professional is approved, or the new customer completes a
-- first booking (that trigger arrives with the booking flow). Until then the referral is pending.

-- Every user's personal code, made the first time it is needed. Same alphabet as QR codes (no 0/O, 1/I/L).
CREATE TABLE referral_codes (
  user_id     uuid PRIMARY KEY REFERENCES users (id),
  code        text NOT NULL UNIQUE CHECK (code ~ '^[A-HJKMNP-Z2-9]{6}$'),
  created_at  timestamptz NOT NULL DEFAULT now()
);

-- Who invited whom. Only a new account can be referred, once, and never by itself.
CREATE TABLE referrals (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  referrer_id    uuid NOT NULL REFERENCES users (id),
  referred_id    uuid NOT NULL UNIQUE REFERENCES users (id),
  status         text NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'qualified', 'cancelled')),
  -- Set when it qualifies: what each side was then, which picks the reward rule.
  referrer_type  text CHECK (referrer_type IN ('customer', 'provider')),
  referred_type  text CHECK (referred_type IN ('customer', 'provider')),
  qualified_at   timestamptz,
  cancelled_at   timestamptz,
  cancelled_by   uuid REFERENCES users (id),
  cancel_reason  text CHECK (char_length(cancel_reason) <= 500),
  created_at     timestamptz NOT NULL DEFAULT now(),
  CHECK (referrer_id <> referred_id),
  CHECK (status <> 'qualified' OR (qualified_at IS NOT NULL AND referrer_type IS NOT NULL AND referred_type IS NOT NULL)),
  CHECK (status <> 'cancelled' OR (cancelled_at IS NOT NULL AND cancelled_by IS NOT NULL))
);
CREATE INDEX ix_referrals_referrer ON referrals (referrer_id, created_at DESC);
CREATE INDEX ix_referrals_created ON referrals (created_at DESC);
CREATE INDEX ix_referrals_cancelled_by ON referrals (cancelled_by);

-- One rule per pair (who invites → who joins). Off until an admin sets it up.
--   customer rewards: none or booking_credit; provider rewards: none or cash, and fee_waiver for the new professional.
CREATE TABLE referral_rules (
  referrer_type          text NOT NULL CHECK (referrer_type IN ('customer', 'provider')),
  referred_type          text NOT NULL CHECK (referred_type IN ('customer', 'provider')),
  is_active              boolean NOT NULL DEFAULT false,
  referrer_reward        text NOT NULL DEFAULT 'none',
  referrer_amount_paise  bigint NOT NULL DEFAULT 0 CHECK (referrer_amount_paise BETWEEN 0 AND 10000000),
  referred_reward        text NOT NULL DEFAULT 'none',
  referred_amount_paise  bigint NOT NULL DEFAULT 0 CHECK (referred_amount_paise BETWEEN 0 AND 10000000),
  -- Most rewards one referrer can earn under this rule in a calendar month (India time); NULL: no limit.
  monthly_cap            integer CHECK (monthly_cap BETWEEN 1 AND 1000),
  updated_by             uuid REFERENCES users (id),
  updated_at             timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (referrer_type, referred_type),
  CHECK (CASE referrer_type WHEN 'customer' THEN referrer_reward IN ('none', 'booking_credit')
                            ELSE referrer_reward IN ('none', 'cash') END),
  CHECK (CASE referred_type WHEN 'customer' THEN referred_reward IN ('none', 'booking_credit')
                            ELSE referred_reward IN ('none', 'cash', 'fee_waiver') END),
  CHECK ((referrer_reward IN ('none') OR referrer_amount_paise > 0)
     AND (referred_reward IN ('none', 'fee_waiver') OR referred_amount_paise > 0)),
  CHECK (NOT is_active OR referrer_reward <> 'none' OR referred_reward <> 'none')
);
CREATE INDEX ix_referral_rules_updated_by ON referral_rules (updated_by);
INSERT INTO referral_rules (referrer_type, referred_type) VALUES
  ('customer', 'customer'), ('customer', 'provider'), ('provider', 'customer'), ('provider', 'provider');

-- Rewards earned, one row per person per qualified referral. The amount is copied from the rule at that moment.
--   booking_credit: earned → used (by a booking, later) or cancelled
--   cash:           earned → paid (admin, by hand) or cancelled
--   fee_waiver:     used at once (a 'waived' joining-fee record is written)
CREATE TABLE referral_rewards (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  referral_id   uuid NOT NULL REFERENCES referrals (id),
  user_id       uuid NOT NULL REFERENCES users (id),
  side          text NOT NULL CHECK (side IN ('referrer', 'referred')),
  kind          text NOT NULL CHECK (kind IN ('booking_credit', 'cash', 'fee_waiver')),
  amount_paise  bigint NOT NULL CHECK (amount_paise >= 0),
  status        text NOT NULL DEFAULT 'earned' CHECK (status IN ('earned', 'paid', 'used', 'cancelled')),
  settled_at    timestamptz,
  settled_by    uuid REFERENCES users (id),
  note          text CHECK (char_length(note) <= 500),
  created_at    timestamptz NOT NULL DEFAULT now(),
  UNIQUE (referral_id, side),
  CHECK (status <> 'paid' OR kind = 'cash'),
  CHECK (status IN ('earned', 'used') OR (settled_at IS NOT NULL AND settled_by IS NOT NULL))
);
CREATE INDEX ix_referral_rewards_user ON referral_rewards (user_id, created_at DESC);
CREATE INDEX ix_referral_rewards_status ON referral_rewards (status, created_at DESC);
CREATE INDEX ix_referral_rewards_settled_by ON referral_rewards (settled_by);

-- Welcome offers for new customers: a discount on their first bookings. Set up now; applied by the booking flow.
CREATE TABLE offers (
  id                      uuid PRIMARY KEY DEFAULT uuidv7(),
  name_en                 text NOT NULL CHECK (char_length(name_en) BETWEEN 1 AND 120),
  name_hi                 text CHECK (char_length(name_hi) BETWEEN 1 AND 120),
  discount_kind           text NOT NULL CHECK (discount_kind IN ('percent', 'flat')),
  percent_off             integer CHECK (percent_off BETWEEN 1 AND 100),
  flat_off_paise          bigint CHECK (flat_off_paise BETWEEN 100 AND 10000000),
  max_discount_paise      bigint CHECK (max_discount_paise BETWEEN 100 AND 10000000),
  min_booking_paise       bigint NOT NULL DEFAULT 0 CHECK (min_booking_paise BETWEEN 0 AND 100000000),
  first_bookings          integer NOT NULL DEFAULT 1 CHECK (first_bookings BETWEEN 1 AND 10),
  valid_days_after_signup integer CHECK (valid_days_after_signup BETWEEN 1 AND 365),
  category_id             uuid REFERENCES categories (id),
  region_id               uuid REFERENCES regions (id),
  starts_at               timestamptz,
  ends_at                 timestamptz,
  is_active               boolean NOT NULL DEFAULT false,
  created_by              uuid NOT NULL REFERENCES users (id),
  updated_by              uuid NOT NULL REFERENCES users (id),
  created_at              timestamptz NOT NULL DEFAULT now(),
  updated_at              timestamptz NOT NULL DEFAULT now(),
  CHECK (CASE discount_kind WHEN 'percent' THEN percent_off IS NOT NULL AND flat_off_paise IS NULL
                            ELSE flat_off_paise IS NOT NULL AND percent_off IS NULL AND max_discount_paise IS NULL END),
  CHECK (starts_at IS NULL OR ends_at IS NULL OR starts_at < ends_at)
);
CREATE INDEX ix_offers_created ON offers (created_at DESC);
CREATE INDEX ix_offers_category ON offers (category_id);
CREATE INDEX ix_offers_region ON offers (region_id);
CREATE INDEX ix_offers_created_by ON offers (created_by);
CREATE INDEX ix_offers_updated_by ON offers (updated_by);
CREATE TRIGGER trg_offers_updated_at BEFORE UPDATE ON offers
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

INSERT INTO permissions (code, description) VALUES
  ('referrals.manage', 'Set referral rewards and welcome offers; settle and cancel rewards')
ON CONFLICT (code) DO NOTHING;
INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'referrals.manage')
ON CONFLICT DO NOTHING;
