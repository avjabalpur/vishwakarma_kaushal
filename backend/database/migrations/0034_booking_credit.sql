-- 0034: customers' referral booking credit used on bookings, and customer referrals qualifying (decision 2026-12-13).
--   * A referred customer's referral qualifies when their first booking is completed.
--   * When a booking is completed, the customer's earned booking credit (oldest first) pays what is left after any
--     welcome-offer discount. A credit can be used in parts across bookings: used_paise grows and the reward becomes
--     'used' when nothing is left. Each use is recorded in booking_credit_uses. Credit earned by a completion is used
--     from the next booking on.
--   * The customer pays the professional total_paise - offer_discount_paise - credit_paise; the platform owes the
--     professional the discount and the credit.

ALTER TABLE referral_rewards
  ADD COLUMN used_paise bigint NOT NULL DEFAULT 0,
  ADD CONSTRAINT ck_referral_rewards_used CHECK (used_paise >= 0 AND used_paise <= amount_paise AND (used_paise = 0 OR kind = 'booking_credit'));

-- Earned credit a customer can still use, oldest first.
CREATE INDEX ix_referral_rewards_credit ON referral_rewards (user_id, created_at)
  WHERE kind = 'booking_credit' AND status = 'earned';

CREATE TABLE booking_credit_uses (
  booking_id    uuid NOT NULL REFERENCES bookings (id),
  reward_id     uuid NOT NULL REFERENCES referral_rewards (id),
  amount_paise  bigint NOT NULL CHECK (amount_paise > 0),
  created_at    timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (booking_id, reward_id)
);
CREATE INDEX ix_booking_credit_uses_reward ON booking_credit_uses (reward_id);

ALTER TABLE bookings
  ADD COLUMN credit_paise bigint CHECK (credit_paise >= 0),
  ADD CONSTRAINT ck_bookings_credit CHECK (
    credit_paise IS NULL OR (total_paise IS NOT NULL AND COALESCE(offer_discount_paise, 0) + credit_paise <= total_paise));
