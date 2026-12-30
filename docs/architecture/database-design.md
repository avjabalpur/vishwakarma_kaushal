# Database Design

**Status:** Draft for discussion  
**Last updated:** 2026-12-05  
**Applies to:** `backend/database/` (PostgreSQL 19 + PostGIS 3.7; compatible with 18)

This document defines the Vishwakarma Kaushal database: the decisions behind it, naming and type conventions, every table with its constraints, the index plan, data-protection rules, and the order of the first migrations. The API that uses it is described in [`backend-api-architecture.md`](./backend-api-architecture.md).

---

## Contents

1. [Decisions](#1-decisions)
2. [Conventions](#2-conventions)
3. [Module overview](#3-module-overview)
4. [`identity`: people and login](#4-identity-people-and-login)
5. [`catalog`: categories and regions](#5-catalog-categories-and-regions)
6. [`storage`: uploaded files](#6-storage-uploaded-files)
7. [`provider`: professional profiles](#7-provider-professional-profiles)
8. [`verification`: approving providers](#8-verification-approving-providers)
9. [`marketplace`: requests, quotations, bookings, reviews, complaints](#9-marketplace-requests-quotations-bookings-reviews-complaints)
10. [`notification`: in-app notifications](#10-notification-in-app-notifications)
11. [`audit`: admin and sensitive actions](#11-audit-admin-and-sensitive-actions)
12. [Status lifecycles](#12-status-lifecycles)
13. [Key queries and indexes](#13-key-queries-and-indexes)
14. [Data protection and retention](#14-data-protection-and-retention)
15. [Performance and scaling](#15-performance-and-scaling)
16. [Database roles and security](#16-database-roles-and-security)
17. [Migrations](#17-migrations)
18. [Deferred: not built now](#18-deferred-not-built-now)
19. [Open decisions](#19-open-decisions)

---

## 1. Decisions

| # | Decision | Choice | Why |
|---|---|---|---|
| D1 | Accounts | **One account per person** with roles (`customer`, `provider`, `admin`). A provider is a user who also has a provider profile | One login and one phone number; providers can also book services |
| D1a | Roles and permissions | **Roles are data** (`roles`), **permissions are code-defined**; the API authorizes by permission | A new role is an insert, not a migration or deploy |
| D1b | Authentication | **JWT for web and mobile**: short-lived access token + rotating refresh token; web keeps both in `httpOnly` cookies; `security_stamp` gives instant revocation | Decision 2026-12-05: one token model for both clients |
| D2 | Provider service area | **Base location point + travel radius (km)** | Simple for providers to set, fast to search with PostGIS. Pincode/area selection can be added later |
| D3 | Translated reference data | **Translation tables** (`category_translations`, …) keyed by locale | Adding a third language needs no schema change |
| D4 | Schema | **All tables in the default `public` schema** (decision 2026-12-05, replacing an earlier one-schema-per-module design). Modules are a grouping in code and docs, not in the database; table names are self-explanatory (e.g. `verification_applications`) | Simpler SQL, tools and permissions; the module split adds little at this size |
| D5 | Scope | **Full marketplace in the first build**: discovery, provider verification, service requests, quotations, bookings, reviews, complaints | Product decision (2026-12-05): there is no later phase for these |
| D6 | OTP | **Fixed code `010101`** through a configurable OTP provider. No SMS or WhatsApp yet | Development speed. The API refuses to start in `Production` while the fixed code is enabled |
| D7 | Verification history | **Separate `applications` per submission**, with an event history | Rejected/re-submitted applications keep their full history for reviewers |
| D8 | Payments | **Not stored.** Customers pay providers directly; the booking records the agreed amount | Payment gateway, commission and refunds are not decided |
| D9 | Verification evidence | **Full Aadhaar card required** (identity only, not community proof); every other evidence type optional | Product decision (2026-12-05). Stored as data in `evidence_types`, so it can change without code. **Legal review required before launch** (section 14.1) |
| D10 | Phone number visibility | Customer and provider see each other's phone number and exact address **only after a booking is confirmed** | Privacy; keeps the agreement inside the app |
| D11 | Reviews | **Published immediately**; admins can hide abusive ones | Product decision (2026-12-05) |
| D12 | Retention | Verification documents are **never deleted** (decision 2026-12-09, replaces the 90-day rule); audit log kept **3 years** | Reviewers and the audit trail always have the original evidence. Legal review must confirm this against the DPDP Act and UIDAI guidance |
| D13 | Categories | 16 trades and 86 services, listed in [`docs/product/service-categories.md`](../product/service-categories.md) | Product decision (2026-12-05) |

---

## 2. Conventions

| Topic | Convention |
|---|---|
| Names | `snake_case`; plural table names; all in `public`, so names must be unambiguous without a prefix (`verification_applications`, not `applications`) |
| Primary keys | `id uuid PRIMARY KEY DEFAULT uuidv7()`. The API normally generates UUID v7 (`Guid.CreateVersion7()`); the default is a safety net. Time-ordered, index-friendly, not guessable |
| Foreign keys | `<entity>_id`, always with a real `FOREIGN KEY` and an index |
| Timestamps | `timestamptz`, stored in UTC. Most tables have `created_at` and `updated_at` (`DEFAULT now()`; `updated_at` maintained by a trigger) |
| Dates the user picks | `date` (e.g. preferred booking date), interpreted in `Asia/Kolkata` |
| Money | `bigint` **paise** with `_paise` suffix (`₹250` = `25000`). Never `numeric` floats for money in the API, never `float` in the database |
| Enumerations | `text` + `CHECK (... IN (...))`. Readable in queries; adding a value is a small migration. Values in `snake_case` |
| Booleans | `is_` / `has_` prefix, `NOT NULL` with a default |
| Soft delete | `deleted_at timestamptz` on user-facing records that may need recovery; queries and unique indexes filter `deleted_at IS NULL` |
| Optimistic concurrency | `version integer NOT NULL DEFAULT 1` on records several people edit (provider, application, request, booking). `UPDATE … WHERE id = @Id AND version = @Version` |
| Phone numbers | `text` in E.164 (`+919876543210`), checked with a regex; the API validates Indian mobile numbers |
| Locale codes | `text` checked as `^[a-z]{2}(-[A-Z]{2})?$` (`en`, `hi`), not a fixed list, so new languages need no migration |
| Location | `geography(Point, 4326)` (longitude/latitude, distances in metres) |
| Flexible data | `jsonb` only where rules are not decided (e.g. extra community evidence fields), always with `DEFAULT '{}'` |
| Snapshots | Bookings and requests **copy** the address they were made for, so later edits to a saved address don't change history |

Shared trigger used by every table with `updated_at`:

```sql
CREATE FUNCTION public.set_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
  NEW.updated_at := now();
  RETURN NEW;
END $$;

-- per table, e.g.:
CREATE TRIGGER trg_users_updated_at BEFORE UPDATE ON users
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();
```

The DDL below omits these per-table trigger statements for brevity; each migration includes them.

---

## 3. Module overview

```mermaid
erDiagram
    USERS ||--o{ USER_ROLES : has
    USERS ||--o{ ADDRESSES : saves
    USERS ||--o{ CONSENTS : gives
    USERS ||--o| PROVIDERS : "may have"

    CATEGORIES ||--o{ CATEGORIES : "parent of"
    CATEGORIES ||--o{ CATEGORY_TRANSLATIONS : "named in"
    REGIONS ||--o{ REGIONS : "parent of"

    PROVIDERS ||--o{ PROVIDER_SERVICES : offers
    CATEGORIES ||--o{ PROVIDER_SERVICES : "offered as"
    PROVIDERS ||--o{ WORK_PHOTOS : shows
    PROVIDERS ||--o{ APPLICATIONS : submits

    APPLICATIONS ||--o| COMMUNITY_DETAILS : includes
    APPLICATIONS ||--o{ VERIFICATION_DOCUMENTS : includes
    APPLICATIONS ||--o{ APPLICATION_EVENTS : "history"
    EVIDENCE_TYPES ||--o{ VERIFICATION_DOCUMENTS : "type of"

    USERS ||--o{ SERVICE_REQUESTS : "creates (customer)"
    CATEGORIES ||--o{ SERVICE_REQUESTS : "for"
    SERVICE_REQUESTS ||--o{ QUOTATIONS : receives
    PROVIDERS ||--o{ QUOTATIONS : sends
    QUOTATIONS ||--o| BOOKINGS : "accepted into"
    PROVIDERS ||--o{ BOOKINGS : fulfils
    BOOKINGS ||--o{ BOOKING_EVENTS : "history"
    BOOKINGS ||--o| REVIEWS : "rated by"
    BOOKINGS ||--o{ COMPLAINTS : "disputed by"

    FILES ||--o{ VERIFICATION_DOCUMENTS : stores
    FILES ||--o{ WORK_PHOTOS : stores
    USERS ||--o{ NOTIFICATIONS : receives
```

All tables are in the `public` schema. They are grouped by module here (and in the migration files) for readability only:

| Module | Owns | Tables |
|---|---|---|
| `identity` | People, roles and permissions, login, consent, saved addresses | `users`, `roles`, `permissions`, `role_permissions`, `user_roles`, `otp_challenges`, `refresh_tokens`, `consents`, `addresses` |
| `catalog` | What can be offered and where | `categories`, `category_translations`, `regions`, `region_translations` |
| `storage` | Metadata for every uploaded file (files themselves in S3) | `files` |
| `provider` | A professional's public business profile | `providers`, `provider_services`, `provider_languages`, `work_photos` |
| `verification` | Proving community membership and identity | `evidence_types`, `evidence_type_translations`, `verification_applications`, `verification_application_events`, `community_details`, `verification_documents` |
| `marketplace` | Customers hiring providers | `service_requests`, `request_photos`, `quotations`, `bookings`, `booking_events`, `reviews`, `complaints` |
| `notification` | In-app notifications | `notifications` |
| `audit` | Who did what (admins, document views) | `audit_log` |


---

## 4. `identity`: people and login

The full DDL is in `backend/database/migrations/0002_identity.sql`; the key parts:

```sql
CREATE TABLE users (
  id                uuid PRIMARY KEY DEFAULT uuidv7(),
  phone_e164        text NOT NULL CHECK (phone_e164 ~ '^\+[1-9][0-9]{7,14}$'),
  display_name      text CHECK (char_length(display_name) BETWEEN 1 AND 100),
  preferred_locale  text NOT NULL DEFAULT 'en' CHECK (preferred_locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  status            text NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'blocked', 'deleted')),
  security_stamp    uuid NOT NULL DEFAULT gen_random_uuid(),   -- see 4.2
  last_login_at     timestamptz,
  home_region_id    uuid REFERENCES regions (id),   -- customer's city (live when chosen); NULL: not served yet (0025)
  onboarded_at      timestamptz,                    -- customer onboarding finished (0025)
  created_at        timestamptz NOT NULL DEFAULT now(),
  updated_at        timestamptz NOT NULL DEFAULT now()
);
-- one live account per phone number; deleted accounts are anonymised (section 14)
CREATE UNIQUE INDEX ux_users_phone ON users (phone_e164) WHERE status <> 'deleted';
CREATE INDEX ix_users_home_region ON users (home_region_id) WHERE home_region_id IS NOT NULL;
```

**Customer onboarding** (migration 0025, decision 2026-12-09): the first sign-in creates the account; the web then asks once for name, language, city (a live city, or "not listed") and acceptance of the terms and privacy policy. Saving sets `onboarded_at` and adds `consents` rows (`terms`, `privacy`) with the policy version (`CustomerPolicies.TermsVersion`, a draft until the legal pages exist). A home address is optional at this point (`addresses`, up to 10 per user, one default, city must be live). Accounts that had a name before 0025 count as onboarded. The API refuses a booking until onboarding is finished (2026-12-30). A customer's waiting requests are limited by the setting `customer.max_open_requests`, and the same request (service, address, date, shared time) cannot be sent twice while it waits.

### 4.1 Roles and permissions

**Roles are data; permissions are defined by code.** The API never checks a role name. It checks permissions, such as `verification.review`.

```sql
CREATE TABLE roles (
  code         text PRIMARY KEY,          -- 'customer', 'provider', 'admin', later e.g. 'verifier'
  name         text NOT NULL,
  description  text,
  is_system    boolean NOT NULL DEFAULT false
);

CREATE TABLE permissions (
  code         text PRIMARY KEY,          -- 'verification.review', 'catalog.manage' …
  description  text NOT NULL
);

CREATE TABLE role_permissions (
  role_code        text REFERENCES roles (code) ON DELETE CASCADE,
  permission_code  text REFERENCES permissions (code),
  PRIMARY KEY (role_code, permission_code)
);

CREATE TABLE user_roles (
  user_id     uuid REFERENCES users (id),
  role_code   text REFERENCES roles (code),
  granted_at  timestamptz NOT NULL DEFAULT now(),
  granted_by  uuid REFERENCES users (id),
  PRIMARY KEY (user_id, role_code)
);
```

Initial permissions (seeded in `0002`):

| Permission | customer | provider | admin | super_admin (`0044`) |
|---|:-:|:-:|:-:|:-:|
| `marketplace.request.create`, `marketplace.booking.create`, `marketplace.review.create`, `marketplace.complaint.create` | ✅ | | | |
| `provider.profile.manage`, `verification.apply`, `marketplace.quotation.create`, `marketplace.booking.fulfil` | | ✅ | | |
| `verification.review`, `verification.documents.view`, `provider.suspend`, `catalog.manage`, `marketplace.review.moderate`, `marketplace.complaint.manage`, `marketplace.booking.manage`, `users.view`, `audit.view` and the other administration permissions added later | | | ✅ | ✅ |
| `users.roles.manage`, `settings.manage` (reserved) | | | | ✅ |

| Change | What it takes |
|---|---|
| **Add a role** (e.g. `verifier` for samaj coordinators) | Insert into `roles` + `role_permissions`. No migration, no code change, no deploy |
| **Change what a role can do** | Insert/delete `role_permissions` rows |
| **Add a new kind of action** | New permission code in the API **and** a migration that inserts it, because code must check it |

Rules:
- Every user gets `customer` at sign-up. `provider` is added when they start onboarding; it does **not** mean approved. Approval is `providers.status`, which the Application layer checks for quoting and taking bookings. `admin` is granted only by a Super Admin.
- **Super Admin (decision 2026-12-29):** only `super_admin` holds `users.roles.manage` and `settings.manage`; the API refuses to add them to any other role (`Permissions.Reserved`) or to change the `super_admin` role. Only a Super Admin blocks or unblocks someone who holds any administration permission. A Super Admin cannot remove their own role or block themselves, and the last active one cannot be removed or blocked.
- A migration that gives `admin` a new permission gives it to `super_admin` too.
- The first Super Admin on a server is made with `backend/database/setup/first_super_admin.psql` after that person has signed in once. Development gets one from the seed.
- `customer`, `provider`, `admin` and `super_admin` are `is_system` roles and cannot be deleted.
- Granting or removing a role changes the user's `security_stamp` (4.2), so the change applies on their next request.

### 4.2 OTP and tokens

```sql
CREATE TABLE otp_challenges (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  phone_e164    text NOT NULL,
  code_hash     text NOT NULL,                                -- never the plain code, even for the fixed code
  purpose       text NOT NULL DEFAULT 'login' CHECK (purpose IN ('login')),
  attempts      smallint NOT NULL DEFAULT 0 CHECK (attempts BETWEEN 0 AND 5),
  expires_at    timestamptz NOT NULL,
  consumed_at   timestamptz,
  request_ip    inet,
  created_at    timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_otp_phone_created ON otp_challenges (phone_e164, created_at DESC);
```

- The fixed code `010101` is still generated, hashed and stored on request, but verify accepts it directly without checking the stored challenge (no expiry, not single use; decision 2026-12-06). Random codes are verified against the challenge with expiry and attempt limits.

```sql
CREATE TABLE refresh_tokens (                         -- web and mobile
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id       uuid NOT NULL REFERENCES users (id),
  family_id     uuid NOT NULL,                                -- one login on one device; all rotations share it
  client_type   text NOT NULL CHECK (client_type IN ('web', 'mobile')),
  token_hash    bytea NOT NULL UNIQUE,                        -- SHA-256; the token itself is never stored
  user_agent    text,
  created_at    timestamptz NOT NULL DEFAULT now(),
  expires_at    timestamptz NOT NULL,
  rotated_at    timestamptz,
  revoked_at    timestamptz,
  replaced_by   uuid REFERENCES refresh_tokens (id)
);
CREATE INDEX ix_refresh_family ON refresh_tokens (family_id);
```

- **Access tokens are JWTs and are not stored.** They carry the user id, the refresh-token family id and the user's `security_stamp`.
- **Refresh tokens** are random, stored only as a hash, and **rotated** on every use. Presenting an already-rotated token (outside a short grace period for parallel requests) revokes the whole family, which detects theft.
- **`security_stamp`** gives instant revocation: blocking a user, changing their roles, or "log out of all devices" sets a new stamp, and every access token carrying the old one is rejected on its next request. The stamp check uses a short-lived cache, so it doesn't hit the database on every request.
- Logout revokes the current family; "log out everywhere" revokes all of the user's families and changes the stamp.

CREATE TABLE consents (
  id              uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id         uuid NOT NULL REFERENCES users (id),
  consent_type    text NOT NULL CHECK (consent_type IN ('terms', 'privacy', 'document_verification')),
  policy_version  text NOT NULL,                              -- e.g. '2026-12-01'
  granted_at      timestamptz NOT NULL DEFAULT now(),
  withdrawn_at    timestamptz
);
CREATE INDEX ix_consents_user ON consents (user_id, consent_type);

CREATE TABLE addresses (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id       uuid NOT NULL REFERENCES users (id),
  label         text,                                         -- 'Home', 'Shop'
  line1         text NOT NULL,
  line2         text,
  landmark      text,                                         -- very common in Indian addresses
  locality      text,
  city          text NOT NULL,
  district      text,
  state         text NOT NULL,
  pincode       text NOT NULL CHECK (pincode ~ '^[1-9][0-9]{5}$'),
  region_id     uuid REFERENCES regions (id),
  location      geography(Point, 4326),
  is_default    boolean NOT NULL DEFAULT false,
  created_at    timestamptz NOT NULL DEFAULT now(),
  updated_at    timestamptz NOT NULL DEFAULT now(),
  deleted_at    timestamptz
);
CREATE INDEX ix_addresses_user ON addresses (user_id) WHERE deleted_at IS NULL;
CREATE UNIQUE INDEX ux_addresses_one_default ON addresses (user_id)
  WHERE is_default AND deleted_at IS NULL;
```

---

## 5. `catalog`: categories and regions

```sql
CREATE TABLE categories (
  id          uuid PRIMARY KEY DEFAULT uuidv7(),
  parent_id   uuid REFERENCES categories (id),        -- null = top level (e.g. Carpentry)
  slug        text NOT NULL UNIQUE CHECK (slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'),
  icon        text,                                           -- icon name used by the apps
  sort_order  integer NOT NULL DEFAULT 0,
  is_active   boolean NOT NULL DEFAULT true,
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_categories_parent ON categories (parent_id, sort_order);

CREATE TABLE category_translations (
  category_id  uuid NOT NULL REFERENCES categories (id) ON DELETE CASCADE,
  locale       text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  name         text NOT NULL,
  description  text,
  is_reviewed  boolean NOT NULL DEFAULT false,                -- unreviewed Hindi is tracked, not shipped as final
  PRIMARY KEY (category_id, locale)
);
CREATE INDEX ix_category_translations_name_trgm ON category_translations USING gin (name gin_trgm_ops);
```

- Two levels: top-level trades (Carpentry, Welding, Electrical …) and specific services (Furniture repair, Gate fabrication …). The API enforces the depth limit.
- Providers offer **leaf** categories; search by a top-level category includes its children.

```sql
CREATE TABLE regions (
  id          uuid PRIMARY KEY DEFAULT uuidv7(),
  parent_id   uuid REFERENCES regions (id),
  kind        text NOT NULL CHECK (kind IN ('state', 'district', 'city', 'locality')),
  slug        text NOT NULL,
  center      geography(Point, 4326),
  boundary    geography(MultiPolygon, 4326),                  -- optional, for "is this address in X?"
  operating_status   text NOT NULL DEFAULT 'hidden',          -- cities: hidden | onboarding | live (migration 0017)
  service_radius_km  smallint NOT NULL DEFAULT 25,            -- GPS point within this distance of center = this city
  service_scope      text NOT NULL DEFAULT 'all',             -- cities: all | selected services (migration 0019)
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now(),
  UNIQUE (parent_id, slug)
);
CREATE INDEX ix_regions_boundary ON regions USING gist (boundary);

CREATE TABLE region_translations (
  region_id  uuid NOT NULL REFERENCES regions (id) ON DELETE CASCADE,
  locale     text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  name       text NOT NULL,
  PRIMARY KEY (region_id, locale)
);

-- Which services a city offers when service_scope = 'selected' (migration 0019).
CREATE TABLE region_categories (
  region_id    uuid NOT NULL REFERENCES regions (id) ON DELETE CASCADE,
  category_id  uuid NOT NULL REFERENCES categories (id) ON DELETE CASCADE,   -- a trade or a single service
  created_at   timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (region_id, category_id)
);
CREATE INDEX ix_region_categories_category ON region_categories (category_id);
```

- Launch geography is **data**, never code, as `CLAUDE.md` requires. Admins manage it on the Locations page
  (decision 2026-12-06): `hidden` (default), `onboarding` (professionals can register, customers cannot search yet),
  `live` (open to both). States have no status; a state is listed when one of its cities is. A city needs a `center`
  before it can be offered. Admins can add cities (they start hidden), edit names, centre and radius; every change is
  audited (`region.*`). Lowering a city's status never touches its professionals or bookings.
- `GET /api/v1/regions?audience=providers` lists onboarding + live cities; without it, live only (customers).
- **Services per city** (decision 2026-12-08). A city offers `all` services (the default, also for new cities) or only
  `selected` ones. A `region_categories` row names a trade (covering all its services, also ones added later) or a
  single service. A service is offered in a city when the service and its trade are active, the city is not hidden, and
  the scope is `all` or the city lists the service or its trade. The global `categories.is_active` switch always wins.
  Admins set this per city on the Locations page (`PUT /admin/regions/cities/{id}/services`, audited as
  `region.services_changed`, with a warning listing the services professionals there would stop being found for).
  Narrowing a city never touches `provider_services` or bookings.
- `GET /api/v1/categories?regionId=…&audience=…` lists only what that city offers (empty when the city is not open to
  the audience). Professionals may only add services offered in their base city; services they already offer are kept.
  Customer search, requests and bookings must apply the same rule when they are built.
- Regions also power SEO pages like "Carpenters in Jaipur" (`/services/carpentry/jaipur`) later.

---

## 6. `storage`: uploaded files

```sql
CREATE TABLE files (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  owner_user_id    uuid NOT NULL REFERENCES users (id),
  purpose          text NOT NULL CHECK (purpose IN (
                     'identity_document', 'community_evidence', 'work_photo',
                     'request_photo', 'profile_photo', 'complaint_evidence')),
  storage_key      text NOT NULL UNIQUE,                      -- random S3 key; never contains names or phones
  content_type     text NOT NULL CHECK (content_type IN ('image/jpeg', 'image/png', 'image/webp', 'application/pdf')),
  size_bytes       bigint CHECK (size_bytes > 0),
  checksum_sha256  bytea,
  status           text NOT NULL DEFAULT 'pending_upload'
                     CHECK (status IN ('pending_upload', 'uploaded', 'rejected', 'deleted')),
  scan_status      text NOT NULL DEFAULT 'not_scanned' CHECK (scan_status IN ('not_scanned', 'clean', 'infected')),
  created_at       timestamptz NOT NULL DEFAULT now(),
  uploaded_at      timestamptz,
  deleted_at       timestamptz
);
CREATE INDEX ix_files_owner ON files (owner_user_id, purpose);
CREATE INDEX ix_files_pending ON files (created_at) WHERE status = 'pending_upload';
```

- **No URLs are stored.** The API creates short-lived presigned URLs on demand.
- `purpose` decides who may view a file: `identity_document` and `community_evidence` only the owner and admins; `work_photo` and `profile_photo` are public once the provider is approved.
- Abandoned `pending_upload` rows are cleaned up by a background job.

---

## 7. `provider`: professional profiles

```sql
CREATE TABLE providers (
  id                     uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id                uuid NOT NULL UNIQUE REFERENCES users (id),
  -- no display_name: the provider's name is users.display_name (one name per person; migration 0015)
  business_name          text,
  bio                    text CHECK (char_length(bio) <= 1000),
  experience_years       smallint CHECK (experience_years BETWEEN 0 AND 80),
  profile_photo_file_id  uuid REFERENCES files (id),
  base_location          geography(Point, 4326),
  base_region_id         uuid REFERENCES regions (id),
  service_radius_km      smallint NOT NULL DEFAULT 10 CHECK (service_radius_km BETWEEN 1 AND 100),
  status                 text NOT NULL DEFAULT 'onboarding'
                           CHECK (status IN ('onboarding', 'approved', 'suspended', 'deactivated')),
  is_available           boolean NOT NULL DEFAULT true,       -- provider's own "taking work" switch
  approved_at            timestamptz,
  suspended_at           timestamptz,
  suspension_reason      text,
  pm_vishwakarma_verified_at timestamptz,                    -- admin checked the PM Vishwakarma certificate (0026)
  pm_vishwakarma_verified_by uuid REFERENCES users (id),
  -- read-optimised aggregates, updated in the same transaction as the change that affects them
  rating_avg             numeric(3, 2) NOT NULL DEFAULT 0 CHECK (rating_avg BETWEEN 0 AND 5),
  rating_count           integer NOT NULL DEFAULT 0 CHECK (rating_count >= 0),
  completed_jobs_count   integer NOT NULL DEFAULT 0 CHECK (completed_jobs_count >= 0),
  version                integer NOT NULL DEFAULT 1,
  created_at             timestamptz NOT NULL DEFAULT now(),
  updated_at             timestamptz NOT NULL DEFAULT now(),
  deleted_at             timestamptz,
  CHECK (status <> 'approved' OR (approved_at IS NOT NULL AND base_location IS NOT NULL))
);
```

- `status` is the **listing** state. The review process (submitted, changes requested, rejected …) lives in `verification_applications` (section 8). Approving an application sets `status = 'approved'` in the same transaction.
- A provider appears in search only when `status = 'approved' AND is_available AND deleted_at IS NULL`.
- **PM Vishwakarma priority** (migration 0026, decision 2026-12-09): a professional who uploaded a `pm_vishwakarma_certificate` document is shown first in search, with a badge, only after an admin confirms the document (`pm_vishwakarma_verified_at`/`_by`, audited as `provider.pm_vishwakarma_verified` / `_removed`).

```sql
CREATE TABLE provider_services (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id      uuid NOT NULL REFERENCES providers (id),
  category_id      uuid NOT NULL REFERENCES categories (id),
  pricing_type     text NOT NULL CHECK (pricing_type IN (
                     'per_visit', 'per_hour', 'per_day', 'fixed', 'per_unit', 'starting_from', 'on_inspection')),
  price_min_paise  bigint CHECK (price_min_paise >= 0),
  price_max_paise  bigint CHECK (price_max_paise >= 0),
  unit             text,                                      -- for per_unit, e.g. 'sq_ft', 'running_ft', 'point'
  notes            text CHECK (char_length(notes) <= 500),
  is_active        boolean NOT NULL DEFAULT true,
  created_at       timestamptz NOT NULL DEFAULT now(),
  updated_at       timestamptz NOT NULL DEFAULT now(),
  UNIQUE (provider_id, category_id),
  CHECK (pricing_type = 'on_inspection' OR price_min_paise IS NOT NULL),
  CHECK (price_max_paise IS NULL OR price_max_paise >= price_min_paise),
  CHECK (pricing_type <> 'per_unit' OR unit IS NOT NULL),
  CONSTRAINT ck_provider_services_no_per_visit CHECK (pricing_type <> 'per_visit')   -- migration 0039
);
CREATE INDEX ix_provider_services_category ON provider_services (category_id, provider_id) WHERE is_active;
-- Visit charge (migration 0039, decision 2026-12-25; replaces the per-service "per_visit" price of 0024): one charge
-- per professional, providers.visit_fee_paise (NULL: free visits) and providers.visit_fee_waived_above_paise. It pays
-- for the trip, so it applies to every booking whatever the service's pricing: not charged when the work booked in the
-- same visit costs more than the waiver amount, charged alone when no work is booked. Rule:
-- Domain/Providers/VisitFee.ChargePaise and BookingPricing.Settle. Bookings copy both values when made, so a later
-- change never alters a booking. 'per_visit' stays allowed on bookings only, for old ones.

CREATE TABLE provider_languages (
  provider_id  uuid NOT NULL REFERENCES providers (id) ON DELETE CASCADE,
  locale       text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  PRIMARY KEY (provider_id, locale)
);

CREATE TABLE work_photos (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id  uuid NOT NULL REFERENCES providers (id),
  category_id  uuid REFERENCES categories (id),
  file_id      uuid NOT NULL UNIQUE REFERENCES files (id),
  caption      text CHECK (char_length(caption) <= 200),
  sort_order   integer NOT NULL DEFAULT 0,
  created_at   timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_work_photos_provider ON work_photos (provider_id, sort_order);

-- Portfolio (migration 0031, decision 2026-12-10): past work as projects with up to 6 photos each, up to 20 projects.
-- Published at once on the professional's public page (once approved); admins hide unsuitable ones with a reason the
-- professional sees, and restore them (audited). The photos are labelled "shared by the professional": not checked
-- by us. EXIF/XMP/IPTC metadata (GPS location, camera) is removed on upload. "Verified job" photos taken from
-- completed bookings are a later idea, not built.
CREATE TABLE portfolio_projects (
  id            uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id   uuid NOT NULL REFERENCES providers (id),
  category_id   uuid REFERENCES categories (id),        -- the service (optional)
  title         text NOT NULL CHECK (char_length(title) BETWEEN 3 AND 100),
  description   text CHECK (char_length(description) <= 1000),
  place         text CHECK (char_length(place) <= 80),  -- town or area, never a customer's address
  work_year     smallint CHECK (work_year BETWEEN 1950 AND 2100),
  status        text NOT NULL DEFAULT 'published' CHECK (status IN ('published', 'hidden')),
  hidden_reason text, hidden_by uuid REFERENCES users (id), hidden_at timestamptz,  -- all set when hidden
  version       integer NOT NULL DEFAULT 1,
  created_at    timestamptz NOT NULL DEFAULT now(),
  updated_at    timestamptz NOT NULL DEFAULT now()
);
ALTER TABLE work_photos ADD COLUMN project_id uuid NOT NULL REFERENCES portfolio_projects (id) ON DELETE CASCADE;
CREATE INDEX ix_work_photos_project ON work_photos (project_id, sort_order);
-- Removing a photo or a project marks its files row 'deleted' and removes the stored file.
```

---

## 8. `verification`: approving providers

```sql
CREATE TABLE evidence_types (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  code         text NOT NULL UNIQUE,                          -- 'aadhaar_card', 'pm_vishwakarma_certificate', 'samaj_letter' …
  category     text NOT NULL CHECK (category IN ('identity', 'community', 'skill')),
  is_required  boolean NOT NULL DEFAULT false,                -- policy is data: admins can change it without a migration
  is_active    boolean NOT NULL DEFAULT true,
  sort_order   integer NOT NULL DEFAULT 0,
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE evidence_type_translations (
  evidence_type_id  uuid NOT NULL REFERENCES evidence_types (id) ON DELETE CASCADE,
  locale            text NOT NULL CHECK (locale ~ '^[a-z]{2}(-[A-Z]{2})?$'),
  name              text NOT NULL,
  help_text         text,
  PRIMARY KEY (evidence_type_id, locale)
);
```

- Evidence rules are stored as **data**, not code. Initial rows (decision D9):

| `code` | `category` | `is_required` |
|---|---|---|
| `aadhaar_card` (full card, front and back) | identity | **true** |
| `voter_id`, `pan_card`, `driving_licence` | identity | false |
| `pm_vishwakarma_certificate` | community | false |
| `samaj_letter` (letter from a samaj / community organisation) | community | false |
| `caste_certificate` | community | false |
| `skill_certificate` (ITI, training certificates) | skill | false |
| `work_reference` | skill | false |

- Aadhaar is **identity** evidence only. It is never treated as proof of community membership (`CLAUDE.md`); community membership is judged by the reviewer from the community details and any optional community evidence.
- Changing the rule later (e.g. to masked Aadhaar or "any one identity document") is an update to these rows, with no code change.

```sql
CREATE TABLE verification_applications (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  provider_id      uuid NOT NULL REFERENCES providers (id),
  status           text NOT NULL DEFAULT 'draft' CHECK (status IN (
                     'draft', 'submitted', 'under_review', 'changes_requested', 'approved', 'rejected', 'withdrawn')),
  submitted_at     timestamptz,
  decided_at       timestamptz,
  decided_by       uuid REFERENCES users (id),
  decision_reason  text,                                      -- required for rejected / changes_requested (API rule)
  assigned_to      uuid REFERENCES users (id),       -- reviewer currently handling it
  version          integer NOT NULL DEFAULT 1,
  created_at       timestamptz NOT NULL DEFAULT now(),
  updated_at       timestamptz NOT NULL DEFAULT now()
);
-- at most one open application per provider
CREATE UNIQUE INDEX ux_verification_applications_one_open ON verification_applications (provider_id)
  WHERE status IN ('draft', 'submitted', 'under_review', 'changes_requested');
-- admin review queue, oldest first
CREATE INDEX ix_verification_applications_queue ON verification_applications (submitted_at)
  WHERE status IN ('submitted', 'under_review');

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

CREATE TABLE community_details (
  application_id        uuid PRIMARY KEY REFERENCES verification_applications (id),
  sub_community         text,                                 -- e.g. Lohar, Badhai/Suthar, Sunar, Kansara, Shilpi, Other
  samaj_name            text,
  samaj_city            text,
  reference_name        text,
  reference_phone_e164  text CHECK (reference_phone_e164 ~ '^\+[1-9][0-9]{7,14}$'),
  extra                 jsonb NOT NULL DEFAULT '{}',          -- fields added while the policy is open
  updated_at            timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE verification_documents (
  id                uuid PRIMARY KEY DEFAULT uuidv7(),
  application_id    uuid NOT NULL REFERENCES verification_applications (id),
  evidence_type_id  uuid NOT NULL REFERENCES evidence_types (id),
  file_id           uuid NOT NULL UNIQUE REFERENCES files (id),
  consent_id        uuid NOT NULL REFERENCES consents (id),   -- consent is mandatory for every document
  review_status     text NOT NULL DEFAULT 'pending' CHECK (review_status IN ('pending', 'accepted', 'rejected')),
  review_note       text,
  created_at        timestamptz NOT NULL DEFAULT now(),
  removed_at        timestamptz                               -- 0045: replaced or removed by the professional; kept
);
CREATE INDEX ix_verification_documents_app ON verification_documents (application_id);
```

- Each submission attempt is its own application. A rejected provider who reapplies gets a **new** application; the old one and its documents stay for reviewers (documents are never deleted, section 14). Reapplying is possible only while the profile is not approved (`providers.status` = `onboarding`).
- Replacing or removing a document before the decision sets `removed_at` (migration 0045, decision 2026-12-30); the row and the file stay, and reviewers see them as earlier documents. One type can be uploaded 10 times per application, because every upload is kept. Documents replaced before 0045 were deleted and cannot be brought back.
- A payment on a booking is refused when all payments not disputed would pass what the customer owes: the agreed price plus the visit charge, or after completion the total less discount and credit. Before a price is agreed there is no such limit.
- A suspended professional keeps bookings, payments to the platform, notifications and feedback in the panel, to finish accepted work; new work is refused.
- Checked by the API (2026-12-30): listed prices are ₹1 to ₹1,00,00,000, and a GPS point is at most 100 km from the chosen city's centre.
- Community details are stored **per application**, so reviewers see exactly what was submitted each time.

---

## 9. `marketplace`: requests, quotations, bookings, reviews, complaints

> **Booking flow in use (migration 0027, decision 2026-12-09).** The customer books one professional's service directly
> (from search). The price is agreed inside that booking: a fixed price is the agreed amount from the start; for every
> other pricing the professional sends a quotation on the booking (`quotations.booking_id`, `quote_type = 'final'`), the
> customer accepts or declines, and a revision withdraws the waiting one (`ux_quotations_booking_live`). Every
> booking charges the professional's visit charge copied onto it (none for free visits), waived when the agreed work
> costs more than the copied waiver amount (migration 0039); a booking with a visit charge can also end with the
> visit only. Steps: `requested` → `confirmed` (or `declined`)
> → `in_progress` (started) → `completed` with the customer's 4-digit `completion_code` (replaced after 5 wrong tries).
> The customer cancels until work starts; the professional only after accepting. Phone numbers and the exact address are
> shown to the other side only from `confirmed` on. Photos: `booking_photos` (`request` by the customer, `before` /
> `after` by the professional, up to 5 each), served only to the booking's two sides. Every status change is a
> `booking_events` row and a notification (`booking.*`). The broadcast `service_requests` path below is not used for now;
> its tables stay for a later "compare quotes" feature. Payments are outside the app until a gateway is chosen.
>
> **Jobs over several days (migration 0028, decision 2026-12-09).** The booking stays `in_progress` across visits.
> The main quotation may carry an `expected_finish_date` (copied to the booking on acceptance); the professional changes
> it later only with a reason (`booking_updates.kind = 'finish_date'`). Work updates (`booking_updates.kind =
> 'progress'`: note, optional next visit date, up to 3 `progress` photos linked by `booking_photos.update_id`) keep the
> customer informed. After a price is agreed, further quotations are `kind = 'extra'` and each accepted one is added to
> `agreed_amount_paise`; there is no other way to change the price. `booking_payments` records money paid outside the
> app (advance, instalments, final; cash, UPI, bank transfer or other), recorded by the professional and confirmed or
> disputed by the customer; "paid" counts confirmed payments only.

Two ways work is agreed, both supported:

```mermaid
flowchart LR
    A[Customer] -->|"Fixed-price work"| D[Direct booking<br/>to one provider]
    A -->|"Needs inspection / quote"| R[Service request]
    R -->|"to one provider<br/>or open to nearby"| Q[Quotations]
    Q -->|customer accepts one| B[Booking]
    D --> B
    B --> C[Completed] --> V[Review]
    B -.-> X[Complaint]
```

```sql
CREATE TABLE service_requests (
  id                   uuid PRIMARY KEY DEFAULT uuidv7(),
  customer_id          uuid NOT NULL REFERENCES users (id),
  category_id          uuid NOT NULL REFERENCES categories (id),
  target_provider_id   uuid REFERENCES providers (id),   -- null = open to nearby providers
  title                text NOT NULL CHECK (char_length(title) BETWEEN 3 AND 120),
  description          text NOT NULL CHECK (char_length(description) <= 2000),
  -- address snapshot
  address_line         text NOT NULL,
  locality             text,
  city                 text NOT NULL,
  pincode              text NOT NULL CHECK (pincode ~ '^[1-9][0-9]{5}$'),
  location             geography(Point, 4326) NOT NULL,
  preferred_date       date,
  preferred_time_slot  text NOT NULL DEFAULT 'flexible'
                         CHECK (preferred_time_slot IN ('morning', 'afternoon', 'evening', 'flexible')),
  status               text NOT NULL DEFAULT 'open'
                         CHECK (status IN ('open', 'quoted', 'booked', 'cancelled', 'expired')),
  expires_at           timestamptz NOT NULL,
  cancelled_reason     text,
  version              integer NOT NULL DEFAULT 1,
  created_at           timestamptz NOT NULL DEFAULT now(),
  updated_at           timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_requests_customer ON service_requests (customer_id, created_at DESC);
-- providers look for open requests near them in their categories
CREATE INDEX ix_requests_open_location ON service_requests USING gist (location)
  WHERE status IN ('open', 'quoted') AND target_provider_id IS NULL;
CREATE INDEX ix_requests_open_category ON service_requests (category_id, created_at DESC)
  WHERE status IN ('open', 'quoted');
CREATE INDEX ix_requests_target ON service_requests (target_provider_id, created_at DESC)
  WHERE target_provider_id IS NOT NULL;

CREATE TABLE request_photos (
  request_id  uuid NOT NULL REFERENCES service_requests (id),
  file_id     uuid NOT NULL UNIQUE REFERENCES files (id),
  sort_order  integer NOT NULL DEFAULT 0,
  PRIMARY KEY (request_id, file_id)
);

CREATE TABLE quotations (
  id                 uuid PRIMARY KEY DEFAULT uuidv7(),
  request_id         uuid NOT NULL REFERENCES service_requests (id),
  provider_id        uuid NOT NULL REFERENCES providers (id),
  quote_type         text NOT NULL CHECK (quote_type IN ('final', 'inspection_visit')),
  amount_paise       bigint NOT NULL CHECK (amount_paise >= 0),
  includes_material  boolean NOT NULL DEFAULT false,
  notes              text CHECK (char_length(notes) <= 1000),
  valid_until        timestamptz NOT NULL,
  status             text NOT NULL DEFAULT 'submitted'
                       CHECK (status IN ('submitted', 'withdrawn', 'accepted', 'declined', 'expired')),
  created_at         timestamptz NOT NULL DEFAULT now(),
  updated_at         timestamptz NOT NULL DEFAULT now()
);
-- one live quote per provider per request
CREATE UNIQUE INDEX ux_quotations_one_live ON quotations (request_id, provider_id)
  WHERE status IN ('submitted', 'accepted');
-- at most one accepted quote per request
CREATE UNIQUE INDEX ux_quotations_one_accepted ON quotations (request_id) WHERE status = 'accepted';
CREATE INDEX ix_quotations_provider ON quotations (provider_id, created_at DESC);
```

- `inspection_visit`: the provider charges to come and inspect first, then gives a `final` quote. This matches welding, fabrication and carpentry work.

```sql
CREATE TABLE bookings (
  id                   uuid PRIMARY KEY DEFAULT uuidv7(),
  customer_id          uuid NOT NULL REFERENCES users (id),
  provider_id          uuid NOT NULL REFERENCES providers (id),
  category_id          uuid NOT NULL REFERENCES categories (id),
  request_id           uuid REFERENCES service_requests (id),
  quotation_id         uuid UNIQUE REFERENCES quotations (id),
  provider_service_id  uuid REFERENCES provider_services (id),   -- for direct bookings
  -- address snapshot
  address_line         text NOT NULL,
  locality             text,
  city                 text NOT NULL,
  pincode              text NOT NULL CHECK (pincode ~ '^[1-9][0-9]{5}$'),
  location             geography(Point, 4326) NOT NULL,
  scheduled_date       date NOT NULL,
  -- 2-hour slots (migration 0030): the customer ticks every slot that suits them; the professional confirms one
  preferred_slots      text[] NOT NULL,   -- subset of 08-10, 10-12, 12-14, 14-16, 16-18, 18-20
  time_slot            text CHECK (time_slot IN ('08-10', '10-12', '12-14', '14-16', '16-18', '18-20')),  -- set once confirmed
  respond_by           timestamptz,       -- answer deadline while requested; then the request expires
  expired_at           timestamptz,
  agreed_amount_paise  bigint CHECK (agreed_amount_paise >= 0),          -- null when price is set on inspection
  customer_note        text CHECK (char_length(customer_note) <= 1000),
  status               text NOT NULL DEFAULT 'requested' CHECK (status IN (
                         'requested', 'confirmed', 'in_progress', 'completed', 'cancelled', 'declined', 'expired')),
  cancelled_by         text CHECK (cancelled_by IN ('customer', 'provider', 'admin')),
  cancellation_reason  text,
  confirmed_at         timestamptz,
  completed_at         timestamptz,
  version              integer NOT NULL DEFAULT 1,
  created_at           timestamptz NOT NULL DEFAULT now(),
  updated_at           timestamptz NOT NULL DEFAULT now(),
  CHECK (quotation_id IS NOT NULL OR provider_service_id IS NOT NULL),   -- from a quote, or a direct booking
  CHECK (status <> 'cancelled' OR cancelled_by IS NOT NULL),
  CHECK (status <> 'completed' OR completed_at IS NOT NULL)
);
CREATE INDEX ix_bookings_customer ON bookings (customer_id, scheduled_date DESC);
CREATE INDEX ix_bookings_provider ON bookings (provider_id, scheduled_date DESC);
CREATE INDEX ix_bookings_provider_active ON bookings (provider_id, scheduled_date)
  WHERE status IN ('requested', 'confirmed', 'in_progress');
CREATE INDEX ix_bookings_provider_slot ON bookings (provider_id, scheduled_date, time_slot)   -- slot capacity
  WHERE status IN ('confirmed', 'in_progress');
CREATE INDEX ix_bookings_respond_by ON bookings (respond_by) WHERE status = 'requested';     -- expiry job

-- Scheduling (migration 0030, decision 2026-12-10)
--   providers.slot_capacity smallint NOT NULL DEFAULT 1 (1-10): confirmed jobs per slot. A slot is busy when full;
--   full, blocked and started slots cannot be requested. Multi-day jobs do not block slots (the professional is warned).
--   Answer deadline: booking.response_hours (setting, default 6) after booking, never past the start of the last
--   preferred slot. A background job moves overdue requests to 'expired' and notifies both sides.
CREATE TABLE provider_blocked_dates (          -- days a professional is away; customers cannot request them
  provider_id   uuid NOT NULL REFERENCES providers (id),
  blocked_date  date NOT NULL,
  note          text CHECK (char_length(note) <= 200),   -- private to the professional
  created_at    timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (provider_id, blocked_date)
);

CREATE TABLE booking_time_proposals (          -- another time suggested by the professional; one waits at a time
  id              uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id      uuid NOT NULL REFERENCES bookings (id),
  proposed_by     uuid NOT NULL REFERENCES users (id),
  scheduled_date  date NOT NULL,
  time_slot       text NOT NULL,
  note            text CHECK (char_length(note) <= 500),
  status          text NOT NULL DEFAULT 'submitted' CHECK (status IN ('submitted', 'accepted', 'declined', 'withdrawn')),
  responded_at    timestamptz,
  created_at      timestamptz NOT NULL DEFAULT now()
);
-- On a request: accepting confirms the booking at that time; declining cancels it (by the customer).
-- On a confirmed booking: accepting moves it; declining keeps the original time.

CREATE TABLE booking_events (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id     uuid NOT NULL REFERENCES bookings (id),
  from_status    text,
  to_status      text NOT NULL,
  actor_user_id  uuid REFERENCES users (id),       -- null: the system (expiry job)
  note           text,
  created_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_booking_events_booking ON booking_events (booking_id, created_at);

CREATE TABLE reviews (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id   uuid NOT NULL REFERENCES bookings (id),
  customer_id  uuid NOT NULL REFERENCES users (id),       -- the booking's two sides, whoever wrote it
  provider_id  uuid NOT NULL REFERENCES providers (id),
  author       text NOT NULL CHECK (author IN ('customer', 'provider')),   -- customer: about the professional
  rating       smallint NOT NULL CHECK (rating BETWEEN 1 AND 5),          -- 1 not happy … 5 very happy
  comment      text CHECK (char_length(comment) <= 1000),
  status       text NOT NULL DEFAULT 'published' CHECK (status IN ('published', 'hidden')),
  hidden_reason text,
  hidden_by    uuid REFERENCES users (id),
  hidden_at    timestamptz,
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ux_reviews_booking_author UNIQUE (booking_id, author)          -- one review from each side
);
CREATE INDEX ix_reviews_provider ON reviews (provider_id, created_at DESC) WHERE status = 'published' AND author = 'customer';
CREATE INDEX ix_reviews_customer_published ON reviews (customer_id, created_at DESC) WHERE status = 'published' AND author = 'provider';
CREATE INDEX ix_reviews_created ON reviews (created_at DESC);   -- admin list

CREATE TABLE complaints (
  id               uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id       uuid NOT NULL REFERENCES bookings (id),
  raised_by        uuid NOT NULL REFERENCES users (id),
  reason           text NOT NULL CHECK (reason IN (
                     'no_show', 'poor_quality', 'overcharging', 'behaviour', 'safety', 'other')),
  description      text NOT NULL CHECK (char_length(description) <= 2000),
  status           text NOT NULL DEFAULT 'open' CHECK (status IN ('open', 'in_review', 'resolved', 'rejected')),
  assigned_to      uuid REFERENCES users (id),
  resolution_note  text,
  resolved_by      uuid REFERENCES users (id),
  resolved_at      timestamptz,
  created_at       timestamptz NOT NULL DEFAULT now(),
  updated_at       timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_complaints_queue ON complaints (created_at) WHERE status IN ('open', 'in_review');
CREATE INDEX ix_complaints_booking ON complaints (booking_id);
```

- Reviews are **two-way** (decision 2026-12-09): after a `completed` booking its customer rates the professional and its professional rates the customer, once each (API rule, plus `ux_reviews_booking_author`), within `booking.review_window_days` (admin setting, default 30) of completion. A review cannot be edited.
- Adding, hiding or restoring a review recalculates, in the same transaction, `providers.rating_avg / rating_count` (customers' published reviews) and `users.customer_rating_avg / customer_rating_count` (professionals' published reviews).
- Customers' reviews of a professional are public with the customer's first name only. A professional's review of a customer is seen by that customer and admins; other professionals see only the customer's average on a booking.
- **Complaints** (migration 0036, decision 2026-12-13): the booking's customer reports a problem once the professional has accepted (`bookings.confirmed_at` set), with a reason and a description (up to 2000). One open complaint (`open` or `in_review`) per booking at a time (`ux_complaints_open_booking`); another can follow once it is closed. No time limit is set (policy not decided). Admins (`marketplace.complaint.manage`) move it to `in_review` (assigned to them), or `resolved` / `rejected` with a note (up to 1000) the customer sees. The customer is notified (`complaint.updated`) and every change is audited (`entity_type` `complaint`). The professional is not notified automatically, because a complaint can be about safety; the team contacts them and can cancel the booking from the admin bookings page.

### 9.1 Feedback about the platform (migration 0032, decision 2026-12-13)

Signed-in customers and professionals send feedback, suggestions and complaints about the platform itself, not about one booking (those stay in `complaints`). Admins set the status and answer; the sender sees the answer and is notified (`feedback.replied` or `feedback.status_changed`). Every admin change is audited (`entity_type` `app_feedback`). The admin setting `feedback.daily_limit` (default 5) caps messages per person in 24 hours.

```sql
CREATE TABLE app_feedback (
  id           uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id      uuid NOT NULL REFERENCES users (id),
  kind         text NOT NULL CHECK (kind IN ('feedback', 'suggestion', 'complaint')),
  message      text NOT NULL CHECK (char_length(message) BETWEEN 1 AND 2000),
  source       text NOT NULL CHECK (source IN ('website', 'provider_panel')),   -- where the answer links back to
  status       text NOT NULL DEFAULT 'open' CHECK (status IN ('open', 'in_review', 'resolved', 'closed')),
  admin_reply  text, replied_by uuid REFERENCES users (id), replied_at timestamptz,  -- latest answer, seen by the sender
  updated_by   uuid REFERENCES users (id),
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_app_feedback_user ON app_feedback (user_id, created_at DESC);
CREATE INDEX ix_app_feedback_created ON app_feedback (created_at DESC);
CREATE INDEX ix_app_feedback_queue ON app_feedback (created_at DESC) WHERE status IN ('open', 'in_review');
```

Permissions: `feedback.create` (customer, provider), `feedback.manage` (admin).

---

## 10. `notification`: in-app notifications

```sql
CREATE TABLE notifications (
  id          uuid PRIMARY KEY DEFAULT uuidv7(),
  user_id     uuid NOT NULL REFERENCES users (id),
  type        text NOT NULL,                                  -- e.g. 'booking.confirmed', 'application.approved'
  data        jsonb NOT NULL DEFAULT '{}',                    -- ids and values; the apps render translated text
  read_at     timestamptz,
  created_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_notifications_user ON notifications (user_id, created_at DESC);
CREATE INDEX ix_notifications_unread ON notifications (user_id) WHERE read_at IS NULL;
```

- No text is stored: `type` + `data` are turned into English or Hindi by the web and mobile apps, using the same translation files as the rest of the UI.
- SMS, WhatsApp and push delivery come later (section 18).

---

## 11. `audit`: admin and sensitive actions

```sql
CREATE TABLE audit_log (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  occurred_at    timestamptz NOT NULL DEFAULT now(),
  actor_user_id  uuid REFERENCES users (id),
  actor_role     text NOT NULL,
  action         text NOT NULL,                               -- 'application.approved', 'document.viewed', 'review.hidden' …
  entity_type    text NOT NULL,
  entity_id      uuid NOT NULL,
  changes        jsonb NOT NULL DEFAULT '{}',                 -- before/after of changed fields; never document contents
  request_id     text                                         -- trace id, links to logs
);
CREATE INDEX ix_audit_entity ON audit_log (entity_type, entity_id, occurred_at DESC);
CREATE INDEX ix_audit_actor ON audit_log (actor_user_id, occurred_at DESC);
```

- Written for every admin action and **every view of an identity or community document**.
- Append-only: the application role has `INSERT` and `SELECT` only (section 16).
- Designed to be partitioned by month once it grows (section 15).

### 11.1 `app_settings`: platform settings admins change at runtime (migration 0016, decision 2026-12-06)

One value for the whole platform (no per-city overrides). Each setting is a row added by a migration with its type,
limits and default; the code has one constant per key (`AppSettingKeys`). Admins change values only, never create or
delete settings. Secrets and startup configuration never go here (they stay in configuration / the secret store).

```sql
CREATE TABLE app_settings (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),            -- audit_log.entity_id
  key            text NOT NULL UNIQUE,                         -- 'provider.joining_fee.enabled'
  group_code     text NOT NULL,                                -- provider | customer | booking | support | platform
  value_type     text NOT NULL,                                -- boolean | integer | money (paise) | text
  value          jsonb NOT NULL,                               -- CHECK: JSON type matches value_type
  default_value  jsonb NOT NULL,
  min_value      bigint, max_value bigint,                     -- integer / money
  max_length     integer,                                      -- text
  is_public      boolean NOT NULL DEFAULT false,               -- true: returned by GET /api/v1/settings
  sort_order     smallint NOT NULL DEFAULT 0,
  version        integer NOT NULL DEFAULT 1,                   -- optimistic concurrency between admins
  updated_by     uuid REFERENCES users (id),
  updated_at     timestamptz NOT NULL DEFAULT now(),
  created_at     timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE app_setting_translations (setting_id, locale, label, description, is_reviewed);  -- admin labels, en + hi
```

- Settings that belong together may not contradict each other: `commission.min_paise` ≤ `commission.max_paise` (0 = no maximum) and `commission.warning_days` ≤ `commission.due_days`. `support.phone` and `support.email` must be a phone number and an email address, or empty. Checked in `AppSettingCommands`, also on reset.
- Every change writes `audit_log` (`setting.updated` / `setting.reset`, entity type `app_setting`, old and new value).
- Permissions: `settings.view`, `settings.manage` (Super Admin only).
- When a setting affects a record (e.g. a future cancellation window), the record stores the value it was created with;
  changing the setting never rewrites existing records.

### 11.2 `announcements`: banners admins show in the apps (migration 0020, decision 2026-12-08)

```sql
CREATE TABLE announcements (
  id, title_en, title_hi, body_en, body_hi,           -- Hindi optional: English is shown instead
  link_path, link_label_en, link_label_hi,            -- link_path: a page of our own site only ("/services"), never a URL
  tone        text,                                    -- info | offer | warning
  audience    text,                                    -- everyone | guests | customers | providers
  region_id   uuid REFERENCES regions (id),            -- optional city
  starts_at, ends_at, priority, is_dismissible, is_active, created_by, updated_by, created_at, updated_at
);
```

- Website: `everyone`, `guests` (signed out) and `customers` (signed in). Professional panel: `everyone` and `providers`.
- One banner per place: the active one with the highest priority, then the newest, that the visitor has not dismissed.
  Dismissed ids live in the `vk_hidden_announcements` cookie (no account, no personal data), so the server leaves them
  out without a flash.
- A city limits an announcement to professionals based there; website visitors see only announcements without a city
  until customers choose a city.
- `GET /api/v1/announcements?surface=site|provider&regionId=` (public); admin `GET/POST/PUT /api/v1/admin/announcements`
  with `announcements.manage`; every change is audited (`announcement.*`). Switching off replaces deleting.

### 11.3 `promo_links` and `promo_link_daily_scans`: promotion QR codes (migration 0021, decision 2026-12-08)

```sql
CREATE TABLE promo_links (
  id uuid PRIMARY KEY, code text UNIQUE,        -- 6 characters without look-alikes: ^[A-HJKMNP-Z2-9]{6}$
  name text, target_path text,                  -- a page of our own site only (same rule as announcements)
  is_active boolean, starts_at timestamptz, ends_at timestamptz,
  created_by uuid, updated_by uuid, created_at timestamptz, updated_at timestamptz
);
CREATE TABLE promo_link_daily_scans (link_id uuid, day date, scans integer, PRIMARY KEY (link_id, day));
```

- A printed QR code holds `{site}/q/{code}`. The website asks the API where the code points now and redirects there
  (302, not cached) with `utm_source=qr&utm_medium=print&utm_campaign={code}`, so the target can change after printing.
  Unknown, paused, not-yet-started or ended codes open the homepage.
- The code never changes once created. Switching off replaces deleting.
- Scans are a count per day in India time (Asia/Kolkata); no IP address, device or other personal data is stored.
- `POST /api/v1/promo-links/{code}/scan` (public, counts the scan); admin `GET/POST /api/v1/admin/promo-links`,
  `PUT /api/v1/admin/promo-links/{id}`, `GET /api/v1/admin/promo-links/{id}/scans` with `promotions.manage`; every
  change is audited (`promo_link.*`). The QR image is made in the admin's browser (`qrcode` package, high error
  correction), so no outside QR service sees the links.

### 11.4 Referrals and welcome offers (migration 0022, decision 2026-12-08)

Tables: `referral_codes` (one per user, made on first use), `referrals` (who invited whom), `referral_rules` (four
rows: customer/provider inviting customer/provider), `referral_rewards` (one row per side of a qualified referral),
`offers` (welcome offers).

- **Who pays:** the platform pays every reward and discount. Cash rewards are paid by hand and marked paid by an admin,
  like joining fees, until a payment gateway exists.
- **Reward kinds:** customers get `booking_credit`, never cash. Professionals get `cash`. A new professional can
  instead get `fee_waiver`: when approved, a `waived` joining-fee record is written, and approval does not wait for
  a fee. The database checks these combinations.
- **Capture:** an invite link `/r/{code}` stores the code in the `vk_ref` cookie for 30 days. The sign-in form
  sends it (or a typed code) with `POST /auth/otp/verify` as `referralCode`. It counts only when that sign-in creates
  the account; one's own code is ignored, and `verify` never fails because of a code. `POST /auth/otp/request` refuses an
  unknown code (`auth.referral_unknown`), so it can be corrected before the account exists.
- **Qualifying:** the referral stays `pending` until the new user qualifies: approval as a professional (in
  `VerificationReview.DecideAsync`), or a first completed booking as a customer (`ProviderBookings.CompleteAsync`
  calls `ReferralLifecycle.QualifyAsync`). Whichever comes first qualifies the referral. The rule is chosen by what
  each side is at that moment, and its amounts are copied into `referral_rewards`.
- **Using booking credit** (migration 0034, decision 2026-12-13): when a booking is completed, the customer's earned
  credit (oldest first) pays what is left after any welcome-offer discount. A credit can be used in parts:
  `referral_rewards.used_paise` grows and the reward becomes `used` when nothing is left; each use is a row in
  `booking_credit_uses`, and the booking keeps the sum in `bookings.credit_paise`. Credit earned by a completion is
  used from the next booking on. The customer pays the professional `total_paise - offer_discount_paise -
  credit_paise`; the platform owes the professional the rest. Cancelling a partly used credit cancels what is left.
- **Anti-abuse:** one referral per new account; no self-referral; an optional monthly limit per referrer per rule
  (India time); admins can cancel a pending referral or an earned reward, with a reason.
- **Welcome offers:** percent (optional maximum) or flat discount on a new customer's first 1-10 bookings, with an
  optional minimum booking, days after sign-up, service or trade, city and dates.
- **Offers on bookings** (migration 0033, decision 2026-12-13): a new booking keeps (`bookings.offer_id`) the usable offer
  that gives the most on the listed price. Usable = active, started, not ended, within the days after sign-up, for
  every service or this service or its trade, for every city or the booking's city, and used on fewer than
  `first_bookings` of the customer's bookings (cancelled, declined and expired bookings, and completed ones with no
  discount, do not count). At completion the discount is worked out on the final total and stored in
  `bookings.offer_discount_paise` (0 below the minimum). The customer pays the professional `total_paise -
  offer_discount_paise`; the platform owes the professional the discount. Switching an offer off later does not remove
  it from bookings already made.
- **API:** `GET /me/referral`; admin `GET /admin/referral-rules`, `PUT /admin/referral-rules/{referrerType}/{referredType}`,
  `GET /admin/referrals`, `GET /admin/referrals/summary`, `POST /admin/referrals/{id}/cancel`,
  `POST /admin/referral-rewards/{id}/settle`, `GET/POST /admin/offers`, `PUT /admin/offers/{id}`, all with
  `referrals.manage`. Every admin change is audited (`referral_rule.*`, `referral.*`, `referral_reward.*`, `offer.*`).

### 11.5 Platform commission (migration 0042, decision 2026-12-27)

Full design: `docs/architecture/commission.md`.

- **`booking_commissions`**: one row per completed booking with a work amount (total less the visit charge): the
  account type, base, rate (basis points), minimum, maximum, amount charged and due date, copied at completion so a
  later settings change never alters it.
- **`provider_ledger`**: every money movement between the platform and a professional, never updated or deleted. Signed
  `amount_paise`: positive = the professional owes more (`commission`, `payout`, positive `adjustment`), negative = less
  (`offer_credit`, `referral_credit`, `payment`, `waiver`, negative `adjustment`); a `reversal` cancels one earlier
  entry (`reverses_id`, at most once). A CHECK per kind enforces the sign and required fields (method and date for
  money, reason for corrections). Unique per booking and kind for charges and credits.
- **`providers.commission_balance_paise`**: the running balance, changed in the same transaction as each ledger row.
  `commission_blocked_at` is set while an amount is overdue (overdue = balance less commission not yet due) and the
  professional is left out of search and cannot accept requests; `commission_warned_due_on` makes the reminder go once
  per due date.
- Rates, minimum, maximum, due days and reminder days are `app_settings` (`commission.*`), not code.

---

## 12. Status lifecycles

The API (Domain layer) enforces these transitions; each change is recorded in the matching `*_events` table.

**Verification application**

```mermaid
stateDiagram-v2
    [*] --> draft
    draft --> submitted: provider submits
    submitted --> under_review: admin opens
    under_review --> approved
    under_review --> rejected: reason required
    under_review --> changes_requested: note required
    changes_requested --> submitted: provider resubmits
    draft --> withdrawn
    changes_requested --> withdrawn
```

**Provider listing**: `onboarding → approved → suspended ⇄ approved`, `any → deactivated`.

**Service request**

```mermaid
stateDiagram-v2
    [*] --> open
    open --> quoted: first quotation
    quoted --> booked: customer accepts a quotation
    open --> cancelled
    quoted --> cancelled
    open --> expired
    quoted --> expired
```

**Booking**

```mermaid
stateDiagram-v2
    [*] --> requested: direct booking
    [*] --> confirmed: from accepted quotation
    requested --> confirmed: provider accepts
    requested --> declined: provider declines
    requested --> expired: not answered by respond_by
    requested --> cancelled: customer declines suggested time
    confirmed --> in_progress
    in_progress --> completed
    requested --> cancelled
    confirmed --> cancelled
```

Cancellation **rules** (deadlines, fees, refunds) are not decided; the schema records who cancelled and why, nothing more.

---

## 13. Key queries and indexes

### 13.1 Find approved providers for a category near a point

```sql
SELECT p.id, u.display_name, p.rating_avg, p.rating_count, p.experience_years,
       ST_Distance(p.base_location, @Point) AS distance_m
FROM providers p
JOIN users u ON u.id = p.user_id
WHERE p.status = 'approved' AND p.is_available AND p.deleted_at IS NULL
  AND ST_DWithin(p.base_location, @Point, p.service_radius_km * 1000)        -- provider travels this far
  AND EXISTS (
        SELECT 1 FROM provider_services ps
        JOIN categories c ON c.id = ps.category_id
        WHERE ps.provider_id = p.id AND ps.is_active
          AND (c.id = @CategoryId OR c.parent_id = @CategoryId))             -- category or its children
ORDER BY (p.pm_vishwakarma_verified_at IS NOT NULL) DESC,                     -- PM Vishwakarma first (0026)
         p.rating_avg DESC, p.rating_count DESC, distance_m
LIMIT @PageSize OFFSET @Offset;
```

```sql
CREATE INDEX ix_providers_search_location ON providers USING gist (base_location)
  WHERE status = 'approved' AND is_available AND deleted_at IS NULL;
-- name search uses ix_users_display_name_trgm on users (display_name gin_trgm_ops)
```

Because each provider has their own radius, the query first narrows candidates with the spatial index. The API also caps the search at a maximum distance (for example 100 km, the largest allowed radius) by adding `ST_DWithin(p.base_location, @Point, @MaxSearchMeters)` so the index is always used.

### 13.2 Open requests a provider can quote on

```sql
SELECT r.*
FROM service_requests r
WHERE r.status IN ('open', 'quoted') AND r.target_provider_id IS NULL
  AND r.expires_at > now()
  AND r.category_id = ANY (@ProviderCategoryIds)
  AND ST_DWithin(r.location, @ProviderBaseLocation, @ProviderRadiusMeters)
ORDER BY r.created_at DESC
LIMIT 20;
```

Uses `ix_requests_open_location`. Requests sent to one specific provider use `ix_requests_target`.

### 13.3 Index summary

| Purpose | Index |
|---|---|
| Login by phone | `ux_users_phone` |
| Search providers by location / name | `ix_providers_search_location` (partial GiST), `ix_providers_name_trgm` |
| Providers offering a category | `ix_provider_services_category` |
| Category name search | `ix_category_translations_name_trgm` |
| Admin verification queue | `ix_verification_applications_queue` (partial) |
| Open requests near a provider | `ix_requests_open_location` (partial GiST) |
| My bookings (customer / provider) | `ix_bookings_customer`, `ix_bookings_provider`, `ix_bookings_provider_active` |
| Provider reviews | `ix_reviews_provider` (partial) |
| Unread notifications | `ix_notifications_unread` (partial) |
| Audit by record / by admin | `ix_audit_entity`, `ix_audit_actor` |

Every foreign key not covered above also gets a plain B-tree index in its migration.

---

## 14. Data protection and retention

| Rule | How |
|---|---|
| **Minimum personal data** | Only phone, name, addresses, and verification evidence. No date of birth, gender or caste certificate fields unless the verification policy requires them |
| **No Aadhaar numbers in the database** | The Aadhaar card is stored only as an image/PDF file in S3. The number is **never** typed into, extracted to, or searchable in any column, log or analytics event |
| **Consent recorded** | `consents`; every verification document references a consent row |
| **Documents private** | `files` holds keys only; access via short-lived presigned URLs; every view audited |
| **Phone numbers and exact addresses between users** | Hidden until a booking is **confirmed** (decision D10). Before that, providers see only the locality, city and distance of a request; customers see only the provider's public profile. The API enforces this per response |
| **Account deletion** | User status → `deleted`; phone replaced by a non-reversible placeholder, name cleared, refresh tokens revoked and security stamp changed. Verification files are **kept** (D12). Bookings and reviews stay for the other party's records, with the person shown as "Deleted user" |
| **Logs** | OTP codes, access and refresh tokens and document data are never logged; phone numbers are masked |

Clean-up jobs (background service):

| Data | Kept for |
|---|---|
| `otp_challenges` | 24 hours |
| Expired/revoked `refresh_tokens` | 30 days after expiry |
| `files` stuck in `pending_upload` | 24 hours |
| Verification documents (files in S3 and their rows) | **Never deleted** (D12) |
| `audit_log` | 3 years |
| Read notifications | 180 days |

### 14.1 Full Aadhaar card: extra protection and legal review

Decision D9 stores full (unmasked) Aadhaar cards. This is the most sensitive data in the system, so it gets extra controls on top of the rules above:

| Control | Detail |
|---|---|
| Separate encryption key | Aadhaar files are stored under their own S3 prefix, encrypted with a **dedicated KMS key** that only the API's verification role can use |
| Least access | Only admins with the verification permission can request a view URL; URLs expire in 2 minutes; viewing is inline only, not offered as a download |
| Every view audited | `audit_log` row per view (who, when, which application) |
| No copies | Never sent to email, chat, analytics, error tracking or logs; never cached by the web app or CDN |
| Retention | Never deleted (D12). Because the files are kept for good, the other controls here matter more |
| Consent | A specific `document_verification` consent, with the policy version, before upload |

> **Legal review required before launch.** Indian law restricts how private organisations may collect and store Aadhaar, UIDAI recommends using masked Aadhaar, and making Aadhaar mandatory for a private service may not be permitted. The DPDP Act also carries heavy penalties for leaks. Have a lawyer confirm D9. If they advise masked Aadhaar or optional Aadhaar, update the `evidence_types` rows; no code or schema change is needed.

---

## 15. Performance and scaling

| Area | Approach |
|---|---|
| Search | Partial GiST and trigram indexes; rating and job counts stored on `providers` so search never aggregates reviews |
| Pagination | Page/size for admin lists; **keyset** (`WHERE (created_at, id) < (@LastCreatedAt, @LastId)`) for feeds such as notifications and booking history |
| Counting | Avoid `COUNT(*)` on large lists; show "more results" instead of exact totals where possible |
| Write contention | Optimistic concurrency (`version`) instead of long locks; short transactions |
| Growing tables | `audit_log`, `notifications`, `booking_events`, `application_events` are append-heavy; partition by month (declarative partitioning on `created_at`) when they pass a few million rows |
| Connections | `NpgsqlDataSource` pool per API instance; PgBouncer (transaction mode) when instances multiply |
| Observability | `pg_stat_statements` enabled; slow-query log above 200 ms; `EXPLAIN ANALYZE` for new queries on realistic data |
| Backups | Daily full backup + continuous WAL archiving for point-in-time recovery; restore tested regularly |
| Maintenance | Autovacuum tuned for the append-heavy tables; `ANALYZE` after large imports |
| Read scaling | A read replica only if measurements show the primary is the bottleneck; public pages are already cached by the web tier |

---

## 16. Database roles and security

| Role | Permissions | Used by |
|---|---|---|
| `vk_owner` | Owns all database objects | Nobody day to day |
| `vk_migrator` | DDL in `public` | The FluentMigrator run at API startup only (separate connection string) |
| `vk_app` | `SELECT, INSERT, UPDATE, DELETE` on tables; **`INSERT, SELECT` only** on `audit_log` and `*_events` tables | The API at runtime |
| `vk_readonly` | `SELECT` on non-sensitive tables (not `identity` secrets, not `verification`) | Reporting, support |

- The API never connects as owner or migrator.
- TLS required for all connections; credentials from the secret store, never in config files.
- Row-level security is not used at first; ownership is enforced in the Application layer and in SQL `WHERE` clauses. It can be added later for defence in depth.

---

## 17. Migrations

**One-time setup (not a migration):** `backend/database/setup/roles.psql`, run by a database administrator, creates the `vk_migrator` and `vk_app` roles, installs extensions that need administrator rights (PostGIS), and sets default privileges. It is **optional hardening for servers**. Locally (decision 2026-12-05) the API connects as `postgres` from `appsettings.Development.json`, creates the database if missing, and FluentMigrator creates the extensions itself.

Plain SQL files in `backend/database/migrations/`, embedded into the API and applied **automatically at startup by FluentMigrator** under an advisory lock (see `backend-api-architecture.md` §10.4). Applied versions are recorded in `public.schema_migrations`:

| File | Contents |
|---|---|
| `0001_extensions_and_functions.sql` | extensions (no-op if already installed); `public.set_updated_at()` |
| `0002_identity.sql` | users, roles, permissions (with the system roles and permissions seeded), OTP, refresh tokens, consents (addresses come after catalog) |
| `0003_catalog.sql` | categories, regions and their translations |
| `0004_identity_addresses.sql` | addresses (needs `regions`) |
| `0005_storage.sql` | files |
| `0006_provider.sql` | providers, services, languages, work photos |
| `0007_verification.sql` | evidence types, applications, events, community details, documents |
| `0008_marketplace.sql` | requests, photos, quotations, bookings, events, reviews, complaints |
| `0009_notification.sql` | notifications |
| `0010_audit.sql` | audit log |
| `0011_reference_data.sql` | the 16 trades and 86 services from [`service-categories.md`](../product/service-categories.md) with English names (`is_reviewed = true`) and draft Hindi names (`is_reviewed = false`); evidence types (section 8); regions are added once launch cities are chosen |
| `0012_append_only_permissions.sql` | removes `UPDATE`/`DELETE` on audit and `*_events` tables, and all writes on `public.schema_migrations`, from `vk_app` |
| `0013_regions.sql` | 36 states/union territories and 26 major cities with centre points (English + draft Hindi), all **inactive** until launch cities are decided; adds `is_reviewed` to `region_translations` |
| `0019_region_services.sql` | `regions.service_scope` (`all` / `selected`) and `region_categories`: which trades and services each city offers |
| `0020_announcements.sql` | announcements and the `announcements.manage` permission |
| `0021_promo_links.sql` | promotion QR codes, daily scan counts and the `promotions.manage` permission |
| `0022_referrals_and_offers.sql` | referral codes, rules and rewards, welcome offers, and the `referrals.manage` permission |
| `0023_provider_visit_fee.sql` | a provider-wide visit charge; replaced by 0024 |
| `0024_service_visit_fee_waiver.sql` | drops the 0023 columns; `provider_services.visit_fee_waived_above_paise` (visit charge waived above a work amount, per-visit services only); replaced by 0039 |
| `0025_customer_onboarding.sql` | `users.home_region_id` and `users.onboarded_at` for customer onboarding |
| `0026_pm_vishwakarma_and_search.sql` | `providers.pm_vishwakarma_verified_at` / `_by`: admin-confirmed PM Vishwakarma certificate, shown first in search |
| `0027_booking_flow.sql` | Direct booking flow: booking code, city, copied price and visit charge, settled charges, completion code, step times; quotations on a booking; `booking_photos`; file purpose `booking_photo` |
| `0028_booking_progress.sql` | Multi-day jobs: expected finish date, `booking_updates` (progress notes, finish-date changes) with progress photos, extra-work quotations, `booking_payments` (recorded part payments, confirmed by the customer) |
| `0029_booking_reviews.sql` | Two-way reviews: `reviews.author` (one per side per booking), moderation columns, `users.customer_rating_avg / customer_rating_count`, setting `booking.review_window_days` |
| `0030_booking_schedule.sql` | 2-hour slots: `bookings.preferred_slots`, `time_slot` set on confirmation, `respond_by`, `expired` status; `providers.slot_capacity`, `provider_blocked_dates`, `booking_time_proposals`, setting `booking.response_hours`; `booking_events.actor_user_id` nullable (system) |
| `0031_provider_portfolio.sql` | Portfolio: `portfolio_projects` (published/hidden by admins), `work_photos.project_id` |
| `0032_app_feedback.sql` | Feedback about the platform: `app_feedback`, permissions `feedback.create` / `feedback.manage`, setting `feedback.daily_limit` |
| `0033_booking_offers.sql` | `bookings.offer_id` and `offer_discount_paise`: the welcome offer kept on a booking and its discount at completion |
| `0034_booking_credit.sql` | `referral_rewards.used_paise`, `booking_credit_uses`, `bookings.credit_paise`: referral booking credit used on completed bookings |
| `0035_admin_bookings.sql` | Permission `marketplace.booking.manage` (admin: every booking, cancel an open one) and list indexes `ix_bookings_created`, `ix_bookings_status_created` |
| `0036_booking_complaints.sql` | Complaints about bookings: one open per booking (`ux_complaints_open_booking`), admin list index, resolution note limit |
| `0037_business_accounts.sql` | Business accounts: `providers.account_type`, `team_size_band`, `business_terms_accepted_at`; `booking_workers`; booking start code; business evidence category; business fee settings (see `business-accounts.md`) |
| `0038_account_type_requests.sql` | `account_type_requests`: approved professionals ask to switch individual/business; one waiting per professional (`ux_account_type_requests_pending`) |
| `0039_provider_visit_charge.sql` | One visit charge per professional (`providers.visit_fee_paise`, `visit_fee_waived_above_paise`) for every booking; per-visit services become on inspection; drops `provider_services.visit_fee_waived_above_paise` and `ck_bookings_visit_fee` |
| `0040_visit_fee_requests.sql` | `visit_fee_requests`: after approval a visit charge change waits for an admin; keeps the charge it replaced and the reason; one waiting per professional (`ux_visit_fee_requests_pending`) |
| `0041_admin_booking_views.sql` | Partial indexes for the admin booking views: open bookings by schedule (`ix_bookings_open_schedule`), closed ones by schedule, newest first (`ix_bookings_closed_schedule`) |
| `0042_commission.sql` | Platform commission (§11.5): `booking_commissions` (the rule applied to each completed booking), `provider_ledger` (append-only, signed amounts), `providers.commission_balance_paise / commission_blocked_at / commission_warned_due_on`, the `commission.*` settings and the `commission.view` / `commission.manage` permissions |
| `0043_commission_due_days.sql` | Commission due 3 days after completion (was 30) and the reminder 1 day before (was 7): new defaults, and new values unless an admin had changed them; due dates already set stay |
| `0044_super_admin.sql` | `super_admin` role (§4.1): everything `admin` can do plus `users.roles.manage` and `settings.manage`, which are taken from every other role |
| `0046_commission_percent_labels.sql` | Texts of the commission rate settings in percent (still stored as 500 = 5%) and of the payment instructions |

Rules:
- **Never edit an applied migration**; add a new one.
- **Expand, then contract** for changes on live data: add the new column (nullable), deploy code that writes both, backfill, switch reads, then drop the old column in a later migration. No downtime.
- Large indexes on live tables use `CREATE INDEX CONCURRENTLY` (in its own migration, outside a transaction).
- Reference data that the product needs (categories, evidence types, regions) is in migrations, so it reaches every environment.
- **Development seed data** lives in `backend/database/seeds/*.sql`. It is embedded in the API and runs **on every start after migrations, only when `Database:SeedDevelopmentData` is true** (set in `appsettings.Development.json`), in one transaction, in file-name order. Seed scripts must be idempotent (`ON CONFLICT DO NOTHING`, guarded `UPDATE`s). The API **refuses to start** if seeding is enabled in Production.
- Current seeds: `0001_development_admin.sql` (admin `+919999999999` with all roles, so all permissions; sign in with OTP `010101`) and `0002_development_regions.sql` (activates every region locally).
- Hindi category names are added with `is_reviewed = false` until a person reviews them: an admin changes the Hindi or ticks "The Hindi is correct" (same for cities and document types). Other edits keep the draft mark.

---

## 18. Deferred: not built now

| Item | When | Will add |
|---|---|---|
| SMS / WhatsApp OTP | When a vendor is chosen (needs DLT registration) | A new OTP sender; no schema change |
| SMS / WhatsApp / push notifications | Later | `device_tokens`, `outbox_messages` |
| Customer–provider chat | Later | `messaging` schema (conversations, messages) |
| Payments, commission, subscriptions | When gateway and pricing are decided | `payment` schema |
| Provider weekly working hours (e.g. closed on Sundays) | If slot capacity and blocked dates are not enough | `availability_slots` |
| Pincode/area-based service areas | If providers ask for it | `service_areas` |

---

## 19. Open decisions

Resolved on 2026-12-05: phone visibility (D10), evidence types (D9), retention (D12), review publishing (D11), category list (D13).

Still open:

| Decision | Affects | Default until decided |
|---|---|---|
| Legal confirmation of full Aadhaar storage (D9) | `evidence_types` rows | Full Aadhaar required, with section 14.1 controls |
| Launch cities / regions | `regions` rows (status and services per city) | No region restriction in search |
| Request expiry and quotation validity | Configuration | Requests expire after 7 days; quotations valid for 3 days |
| Cancellation and refund policy | Booking rules (schema already records who and why) | Either side may cancel before `in_progress`, with a reason |

When a decision is made, record it as an ADR in `docs/architecture/decisions/` and update this document.
