-- 0045: replaced and removed verification documents are kept (decision 2026-12-30, completes D12 "never deleted").
--   * removed_at NULL: the current document of its type. Set: replaced or removed by the professional before the decision;
--     the row and the file stay for reviewers.
--   * Files deleted before this migration cannot be brought back.

ALTER TABLE verification_documents ADD COLUMN removed_at timestamptz;

CREATE INDEX ix_verification_documents_current ON verification_documents (application_id, evidence_type_id) WHERE removed_at IS NULL;
