-- 0036: customers complain about a booking; admins handle the queue (decision 2026-12-13).
--   * The booking's customer can complain once the professional has accepted (confirmed_at is set). One open
--     complaint (open or in_review) per booking at a time; another can follow after the first is closed.
--   * Admins move it to in_review (assigned to them), or resolve or reject it with a note the customer sees. The
--     customer is notified of each change; every change is audited (entity_type "complaint").

CREATE UNIQUE INDEX ux_complaints_open_booking ON complaints (booking_id) WHERE status IN ('open', 'in_review');
-- Admin list: newest first, optionally one status.
CREATE INDEX ix_complaints_status_created ON complaints (status, created_at DESC);
CREATE INDEX ix_complaints_resolved_by ON complaints (resolved_by) WHERE resolved_by IS NOT NULL;
ALTER TABLE complaints
  ADD CONSTRAINT ck_complaints_resolution_note CHECK (resolution_note IS NULL OR char_length(resolution_note) BETWEEN 1 AND 1000);
