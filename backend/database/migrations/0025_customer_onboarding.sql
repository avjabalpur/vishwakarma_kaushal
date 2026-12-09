-- 0025: customer onboarding (decision 2026-12-09).
--   users.home_region_id  the customer's city (a live city when chosen); NULL when their city is not served yet.
--   users.onboarded_at    when the customer finished onboarding (name, language, city, terms). NULL: not done yet.
-- Terms and privacy acceptance is recorded in consents ('terms', 'privacy') with the policy version.

ALTER TABLE users
  ADD COLUMN home_region_id uuid REFERENCES regions (id),
  ADD COLUMN onboarded_at timestamptz;

CREATE INDEX ix_users_home_region ON users (home_region_id) WHERE home_region_id IS NOT NULL;

-- Accounts that already have a name signed up before this step existed: do not send them through it again.
UPDATE users SET onboarded_at = created_at WHERE display_name IS NOT NULL;
