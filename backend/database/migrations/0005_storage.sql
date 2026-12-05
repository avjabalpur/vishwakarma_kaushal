-- 0005: storage (metadata for files kept in S3; no URLs are stored).

CREATE TABLE files (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  owner_user_id    uuid NOT NULL REFERENCES users (id),
  purpose          text NOT NULL CHECK (purpose IN (
                     'identity_document', 'community_evidence', 'work_photo',
                     'request_photo', 'profile_photo', 'complaint_evidence')),
  storage_key      text NOT NULL UNIQUE,
  content_type     text NOT NULL CHECK (content_type IN ('image/jpeg', 'image/png', 'image/webp', 'application/pdf')),
  size_bytes       bigint CHECK (size_bytes > 0),
  checksum_sha256  bytea,
  status           text NOT NULL DEFAULT 'pending_upload'
                     CHECK (status IN ('pending_upload', 'uploaded', 'rejected', 'deleted')),
  scan_status      text NOT NULL DEFAULT 'not_scanned' CHECK (scan_status IN ('not_scanned', 'clean', 'infected')),
  created_at       timestamptz NOT NULL DEFAULT now(),
  uploaded_at      timestamptz,
  deleted_at       timestamptz,
  CHECK (status <> 'uploaded' OR uploaded_at IS NOT NULL)
);
CREATE INDEX ix_files_owner ON files (owner_user_id, purpose);
CREATE INDEX ix_files_pending ON files (created_at) WHERE status = 'pending_upload';
