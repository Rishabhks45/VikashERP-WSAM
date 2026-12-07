-- Standalone API prerequisite for an existing database.
-- Apply explicitly before starting the updated API. Preserve existing administrator flags.
ALTER TABLE public."Users"
    ADD COLUMN IF NOT EXISTS "isAdmin" boolean NOT NULL DEFAULT FALSE;
