-- 0015: one name per person. A provider's name is users.display_name; providers.display_name is removed.
-- Existing provider names are copied to the user first (only where the user has not set a name yet).

UPDATE users u
SET display_name = p.display_name
FROM providers p
WHERE p.user_id = u.id AND u.display_name IS NULL;

DROP INDEX IF EXISTS ix_providers_name_trgm;
ALTER TABLE providers DROP COLUMN display_name;
