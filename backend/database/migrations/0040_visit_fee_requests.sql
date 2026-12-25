-- 0040: after approval a professional changes the visit charge only through a request an admin approves (decision
-- 2026-12-25, docs/architecture/business-accounts.md §10), so a charge set low at onboarding cannot be raised unseen.
-- The request keeps the charge it replaces (from_*), the new one and the professional's reason. One waiting request
-- per professional; answered and withdrawn requests stay as history.

CREATE TABLE visit_fee_requests (
  id                       uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id              uuid NOT NULL REFERENCES providers (id),
  from_visit_fee_paise     bigint,
  from_waived_above_paise  bigint,
  visit_fee_paise          bigint CHECK (visit_fee_paise > 0),            -- NULL: free visits
  waived_above_paise       bigint CHECK (waived_above_paise > 0),
  reason                   text NOT NULL CHECK (char_length(reason) BETWEEN 5 AND 500),
  status                   text NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'approved', 'rejected', 'withdrawn')),
  decided_by               uuid REFERENCES users (id),
  decided_at               timestamptz,
  decision_reason          text CHECK (char_length(decision_reason) <= 500),
  created_at               timestamptz NOT NULL DEFAULT now(),
  CHECK (waived_above_paise IS NULL OR visit_fee_paise IS NOT NULL),
  CHECK (status NOT IN ('approved', 'rejected') OR (decided_by IS NOT NULL AND decided_at IS NOT NULL)),
  CHECK (status <> 'rejected' OR decision_reason IS NOT NULL)
);
CREATE UNIQUE INDEX ux_visit_fee_requests_pending ON visit_fee_requests (provider_id) WHERE status = 'pending';
CREATE INDEX ix_visit_fee_requests_provider ON visit_fee_requests (provider_id, created_at DESC);
CREATE INDEX ix_visit_fee_requests_queue ON visit_fee_requests (created_at) WHERE status = 'pending';
CREATE INDEX ix_visit_fee_requests_decided_by ON visit_fee_requests (decided_by) WHERE decided_by IS NOT NULL;
