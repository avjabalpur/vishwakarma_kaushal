-- 0038: an approved professional asks to switch between individual and business (decision 2026-12-25,
-- docs/architecture/business-accounts.md). Admins approve (the switch applies) or reject with a reason. One waiting
-- request per professional; answered and withdrawn requests stay as history.

CREATE TABLE account_type_requests (
  id                 uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id        uuid NOT NULL REFERENCES providers (id),
  requested_type     text NOT NULL CHECK (requested_type IN ('individual', 'business')),
  business_name      text CHECK (char_length(business_name) BETWEEN 2 AND 120),
  team_size_band     text CHECK (team_size_band IN ('1_10', '11_25', '26_50', '51_100', '100_plus')),
  terms_accepted_at  timestamptz,                     -- the owner accepted responsibility for their workers
  note               text CHECK (char_length(note) <= 500),
  status             text NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'approved', 'rejected', 'withdrawn')),
  decided_by         uuid REFERENCES users (id),
  decided_at         timestamptz,
  decision_reason    text CHECK (char_length(decision_reason) <= 500),
  created_at         timestamptz NOT NULL DEFAULT now(),
  CHECK (requested_type = 'individual'
         OR (business_name IS NOT NULL AND team_size_band IS NOT NULL AND terms_accepted_at IS NOT NULL)),
  CHECK (requested_type = 'business' OR (team_size_band IS NULL AND terms_accepted_at IS NULL)),
  CHECK (status NOT IN ('approved', 'rejected') OR (decided_by IS NOT NULL AND decided_at IS NOT NULL)),
  CHECK (status <> 'rejected' OR decision_reason IS NOT NULL)
);
CREATE UNIQUE INDEX ux_account_type_requests_pending ON account_type_requests (provider_id) WHERE status = 'pending';
CREATE INDEX ix_account_type_requests_provider ON account_type_requests (provider_id, created_at DESC);
CREATE INDEX ix_account_type_requests_queue ON account_type_requests (created_at) WHERE status = 'pending';
CREATE INDEX ix_account_type_requests_decided_by ON account_type_requests (decided_by) WHERE decided_by IS NOT NULL;
