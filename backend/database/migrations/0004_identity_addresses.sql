-- 0004: saved addresses (needs regions from 0003).

CREATE TABLE addresses (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id       uuid NOT NULL REFERENCES users (id),
  label         text CHECK (char_length(label) <= 40),
  line1         text NOT NULL CHECK (char_length(line1) BETWEEN 1 AND 200),
  line2         text CHECK (char_length(line2) <= 200),
  landmark      text CHECK (char_length(landmark) <= 120),
  locality      text CHECK (char_length(locality) <= 120),
  city          text NOT NULL CHECK (char_length(city) BETWEEN 1 AND 80),
  district      text CHECK (char_length(district) <= 80),
  state         text NOT NULL CHECK (char_length(state) BETWEEN 1 AND 80),
  pincode       text NOT NULL CHECK (pincode ~ '^[1-9][0-9]{5}$'),
  region_id     uuid REFERENCES regions (id),
  location      geography(Point, 4326),
  is_default    boolean NOT NULL DEFAULT false,
  created_at    timestamptz NOT NULL DEFAULT now(),
  updated_at    timestamptz NOT NULL DEFAULT now(),
  deleted_at    timestamptz
);
CREATE INDEX ix_addresses_user ON addresses (user_id) WHERE deleted_at IS NULL;
CREATE INDEX ix_addresses_region ON addresses (region_id) WHERE region_id IS NOT NULL;
CREATE UNIQUE INDEX ux_addresses_one_default ON addresses (user_id)
  WHERE is_default AND deleted_at IS NULL;
CREATE TRIGGER trg_addresses_updated_at BEFORE UPDATE ON addresses
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();
