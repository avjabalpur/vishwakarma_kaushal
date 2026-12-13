-- 0032: feedback about the platform itself (decision 2026-12-13).
-- Signed-in customers and professionals tell us what to improve: feedback, a suggestion or a complaint about the app.
-- This is not about one booking (complaints about a booking stay in the complaints table).
--   * source      where it was sent from: the website or the professional panel (so the reply links back there).
--   * status      open -> in_review -> resolved / closed. An admin can move it to any status.
--   * admin_reply what the admin answers; the sender sees it with their feedback and is notified.
--   * feedback.daily_limit (admin setting): how many a person can send in 24 hours, against spam.

CREATE TABLE app_feedback (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id      uuid NOT NULL REFERENCES users (id),
  kind         text NOT NULL CHECK (kind IN ('feedback', 'suggestion', 'complaint')),
  message      text NOT NULL CHECK (char_length(message) BETWEEN 1 AND 2000),
  source       text NOT NULL CHECK (source IN ('website', 'provider_panel')),
  status       text NOT NULL DEFAULT 'open' CHECK (status IN ('open', 'in_review', 'resolved', 'closed')),
  admin_reply  text CHECK (char_length(admin_reply) BETWEEN 1 AND 2000),
  replied_by   uuid REFERENCES users (id),
  replied_at   timestamptz,
  updated_by   uuid REFERENCES users (id),
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now(),
  CHECK (admin_reply IS NULL OR (replied_by IS NOT NULL AND replied_at IS NOT NULL))
);
-- the sender's list (and the daily limit), newest first
CREATE INDEX ix_app_feedback_user ON app_feedback (user_id, created_at DESC);
-- admin list, newest first; the open queue
CREATE INDEX ix_app_feedback_created ON app_feedback (created_at DESC);
CREATE INDEX ix_app_feedback_queue ON app_feedback (created_at DESC) WHERE status IN ('open', 'in_review');
CREATE INDEX ix_app_feedback_replied_by ON app_feedback (replied_by) WHERE replied_by IS NOT NULL;
CREATE INDEX ix_app_feedback_updated_by ON app_feedback (updated_by) WHERE updated_by IS NOT NULL;
CREATE TRIGGER trg_app_feedback_updated_at BEFORE UPDATE ON app_feedback
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

INSERT INTO permissions (code, description) VALUES
  ('feedback.create', 'Send feedback, suggestions and complaints about the platform'),
  ('feedback.manage', 'Read and answer feedback about the platform')
ON CONFLICT (code) DO NOTHING;

INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('customer', 'feedback.create'),
  ('provider', 'feedback.create'),
  ('admin', 'feedback.manage')
ON CONFLICT DO NOTHING;

WITH inserted AS (
  INSERT INTO app_settings (key, group_code, value_type, value, default_value, min_value, max_value, is_public, sort_order)
  VALUES ('feedback.daily_limit', 'support', 'integer', '5', '5', 1, 100, false, 30)
  ON CONFLICT (key) DO NOTHING
  RETURNING id
)
INSERT INTO app_setting_translations (setting_id, locale, label, description, is_reviewed)
SELECT id, 'en', 'Feedback per person per day',
       'How many feedback messages, suggestions or complaints one person can send in 24 hours.', true
FROM inserted
UNION ALL
SELECT id, 'hi', 'प्रति व्यक्ति प्रति दिन सुझाव',
       'एक व्यक्ति 24 घंटे में कितने सुझाव, प्रतिक्रिया या शिकायतें भेज सकता है।', false
FROM inserted;
