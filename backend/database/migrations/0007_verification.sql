-- 0007: verification (evidence types, applications, history, community details, documents).

CREATE TABLE evidence_types (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  code         text NOT NULL UNIQUE CHECK (code ~ '^[a-z0-9]+(_[a-z0-9]+)*$'),
  category     text NOT NULL CHECK (category IN ('identity', 'community', 'skill')),
  is_required  boolean NOT NULL DEFAULT false,
  is_active    boolean NOT NULL DEFAULT true,
  sort_order   integer NOT NULL DEFAULT 0,
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE TRIGGER trg_evidence_types_updated_at BEFORE UPDATE ON evidence_types
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE evidence_type_translations (
  evidence_type_id  uuid NOT NULL REFERENCES evidence_types (id) ON DELETE CASCADE,
  locale            text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  name              text NOT NULL CHECK (char_length(name) BETWEEN 1 AND 120),
  help_text         text,
  is_reviewed       boolean NOT NULL DEFAULT false,
  PRIMARY KEY (evidence_type_id, locale)
);

CREATE TABLE verification_applications (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id      uuid NOT NULL REFERENCES providers (id),
  status           text NOT NULL DEFAULT 'draft' CHECK (status IN (
                     'draft', 'submitted', 'under_review', 'changes_requested', 'approved', 'rejected', 'withdrawn')),
  submitted_at     timestamptz,
  decided_at       timestamptz,
  decided_by       uuid REFERENCES users (id),
  decision_reason  text,
  assigned_to      uuid REFERENCES users (id),
  version          integer NOT NULL DEFAULT 1,
  created_at       timestamptz NOT NULL DEFAULT now(),
  updated_at       timestamptz NOT NULL DEFAULT now(),
  CHECK (status NOT IN ('approved', 'rejected') OR (decided_at IS NOT NULL AND decided_by IS NOT NULL)),
  CHECK (status NOT IN ('rejected', 'changes_requested') OR decision_reason IS NOT NULL),
  CHECK (status = 'draft' OR status = 'withdrawn' OR submitted_at IS NOT NULL)
);
CREATE UNIQUE INDEX ux_verification_applications_one_open ON verification_applications (provider_id)
  WHERE status IN ('draft', 'submitted', 'under_review', 'changes_requested');
CREATE INDEX ix_verification_applications_provider ON verification_applications (provider_id, created_at DESC);
CREATE INDEX ix_verification_applications_queue ON verification_applications (submitted_at)
  WHERE status IN ('submitted', 'under_review');
CREATE INDEX ix_verification_applications_decided_by ON verification_applications (decided_by) WHERE decided_by IS NOT NULL;
CREATE INDEX ix_verification_applications_assigned_to ON verification_applications (assigned_to) WHERE assigned_to IS NOT NULL;
-- retention job: documents of applications decided more than 90 days ago
CREATE INDEX ix_verification_applications_decided_at ON verification_applications (decided_at) WHERE decided_at IS NOT NULL;
CREATE TRIGGER trg_verification_applications_updated_at BEFORE UPDATE ON verification_applications
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE verification_application_events (
  id              uuid PRIMARY KEY DEFAULT uuidv7(),
  application_id  uuid NOT NULL REFERENCES verification_applications (id),
  from_status     text,
  to_status       text NOT NULL,
  actor_user_id   uuid NOT NULL REFERENCES users (id),
  note            text,
  created_at      timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_verification_application_events_app ON verification_application_events (application_id, created_at);
CREATE INDEX ix_verification_application_events_actor ON verification_application_events (actor_user_id);

CREATE TABLE community_details (
  application_id        uuid PRIMARY KEY REFERENCES verification_applications (id),
  sub_community         text CHECK (char_length(sub_community) <= 80),
  samaj_name            text CHECK (char_length(samaj_name) <= 120),
  samaj_city            text CHECK (char_length(samaj_city) <= 80),
  reference_name        text CHECK (char_length(reference_name) <= 100),
  reference_phone_e164  text CHECK (reference_phone_e164 ~ '^\+[1-9][0-9]{7,14}$'),
  extra                 jsonb NOT NULL DEFAULT '{}' CHECK (jsonb_typeof(extra) = 'object'),
  updated_at            timestamptz NOT NULL DEFAULT now()
);
CREATE TRIGGER trg_community_details_updated_at BEFORE UPDATE ON community_details
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TABLE verification_documents (
  id                uuid PRIMARY KEY DEFAULT uuidv7(),
  application_id    uuid NOT NULL REFERENCES verification_applications (id),
  evidence_type_id  uuid NOT NULL REFERENCES evidence_types (id),
  file_id           uuid NOT NULL UNIQUE REFERENCES files (id),
  consent_id        uuid NOT NULL REFERENCES consents (id),
  review_status     text NOT NULL DEFAULT 'pending' CHECK (review_status IN ('pending', 'accepted', 'rejected')),
  review_note       text,
  created_at        timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_verification_documents_app ON verification_documents (application_id);
CREATE INDEX ix_verification_documents_type ON verification_documents (evidence_type_id);
CREATE INDEX ix_verification_documents_consent ON verification_documents (consent_id);
