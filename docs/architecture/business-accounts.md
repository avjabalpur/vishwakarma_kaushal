# Business accounts (companies with a team)

Status: **built 2026-12-25** on branch `feat/business-accounts` (migration `0037_business_accounts.sql`); waiting for
sign-off on the open questions in §9 before launch.
Requested by an investor after the demo. It sits alongside `database-design.md`, `backend-api-architecture.md` and
`web-architecture.md`. When this ships, the decisions below move into those documents and `CLAUDE.md` §9.

## 1. Problem

Some professionals run a company with a team of 10–100 workers (fabrication, construction, carpentry, painting).
Workers change often, so:

- registering every worker as a provider is too much work and goes out of date within weeks;
- an employee list kept in the app would always be wrong.

The investor's proposal: the company registers **once**, declares its **team size**, the platform works out the
company's fee from the team size, and gives one ID to the **company**, not to each employee. For each job the company
tells the customer who will come, and sends that worker only after the customer agrees.

## 2. Decisions

| # | Decision |
|---|---|
| B1 | A company is a **provider with `account_type = 'business'`**. It reuses everything a professional has: one login, profile, services and prices, slots, search, bookings, quotations, reviews, complaints, portfolio, referrals. There is no separate "organization" entity and no employee accounts. |
| B2 | The **owner** goes through the same verification as an individual professional: community details and the full Aadhaar card. Business documents (GST, Udyam, shop licence) are **optional** evidence types, stored as data, so admins can make them required without a code change. |
| B3 | **Workers are not verified individually.** The business is responsible for anyone it sends, and accepts that in the terms when it chooses the business account. *This changes the product rule "only approved Vishwakarma community members may be service providers": the approved member is the owner, not every worker. It needs explicit sign-off from the owner/investor before launch (§9).* |
| B4 | The business declares a **team size band**: `1_10`, `11_25`, `26_50`, `51_100`, `100_plus`. Bands, not exact numbers, because the number changes every month. It is self-declared and the business can change it any time. |
| B5 | The **business fee for each band is an admin setting** (`app_settings`, money, default ₹0). Subscription pricing is still undecided (`CLAUDE.md` §9), so nothing is hard-coded and **no payment is collected**. The amount is only shown to the business. Whether it is monthly or yearly is part of the same open pricing decision. |
| B6 | For every booking of a business, the business **assigns a worker in the app** (name + phone number) after accepting. The customer sees the worker and taps **Confirm** or **Ask for someone else** (optional reason). This is the record a complaint relies on, so a phone call alone is not enough. |
| B7 | The customer can ask for someone else **up to 3 times** per booking. After that they can still cancel the booking as today. |
| B8 | A business booking can **start only after the customer confirms the worker**, and only with a **4-digit start code** the customer gives the worker at the door. The business enters it to start. 5 wrong codes replace the code (same rule as the completion code). Individual professionals start without a code, as today. |
| B9 | The worker can be changed (reassigned) until the work starts. After that the worker on record is fixed for the booking. Every assignment is kept as history (who was proposed, the customer's answer) and shown to admins. |
| B10 | Customers see a **"Verified business"** badge (vs. "Verified professional") and the team size band on cards and the public page. The worker's name is shown on the booking, never on public pages. |
| B11 | The professional can change the account type only **before approval**. After approval they **request** the switch from their profile page (business: name, team size, acceptance of the responsibility terms; optional note). One request waits at a time and they can withdraw it. Admins answer in the **Account type requests** queue: approve (the switch applies at once, as below) or reject with a reason the professional sees; both are audited (`provider.account_type_request_approved` / `_rejected`) and notified (same types). Table `account_type_requests` (migration `0038_account_type_requests.sql`); answered and withdrawn requests stay as history. An admin can also switch it directly (individual ⇄ business) from the provider's admin page: business name, team size and the admin's confirmation that the owner accepted the responsibility terms, plus a reason the professional sees. Audited (`provider.account_type_changed`, old and new values), permission `providers.manage`, notification `provider.account_type_changed`. Ratings, reviews, documents and past bookings stay. Bookings already confirmed keep the flow they started with: switching to business adds no worker step or start code to them (the start code applies only to bookings that got one); switching to individual removes the start codes of confirmed bookings. |
| B12 | Reviews and ratings belong to the business. The worker's name stays on the booking, for the business's own use and for complaints. |

## 3. What changes for each person

**Business owner (provider portal)**
1. When registering, chooses *Individual professional* or *Business with a team*. For a business: the business name
   (required), team size band, and acceptance of the responsibility-for-workers terms. Sees the business fee for the
   band, if the admin has set one.
2. Completes community details and Aadhaar as the owner, and can upload GST / Udyam / shop licence.
3. On each accepted booking: **Assign worker** (name, phone). Waits for the customer's answer; reassigns if asked.
4. At the door: enters the customer's **start code** to start the work. The rest (quotation, updates, payments,
   completion code) is unchanged.

**Customer**
1. Sees "Verified business · 26–50 people" on search cards and the public page.
2. After the business accepts: a notification "*Ramesh* will come for your booking", with the worker's name and
   phone number on the booking page. **Confirm** or **Ask for someone else**.
3. Once confirmed, the booking shows the **start code** to give the worker on arrival, then later the completion code
   as today.

**Admin**
- The provider list and the application review show the account type and team size band.
- The booking page shows the worker history.
- Business fee per band in *Settings → Professionals*.

## 4. Data model (migration `0037_business_accounts.sql`)

```sql
ALTER TABLE providers
  ADD COLUMN account_type   text NOT NULL DEFAULT 'individual' CHECK (account_type IN ('individual', 'business')),
  ADD COLUMN team_size_band text CHECK (team_size_band IN ('1_10', '11_25', '26_50', '51_100', '100_plus')),
  ADD COLUMN business_terms_accepted_at timestamptz,
  ADD CONSTRAINT ck_providers_business CHECK (
    account_type = 'individual'
    OR (team_size_band IS NOT NULL AND business_name IS NOT NULL AND business_terms_accepted_at IS NOT NULL)),
  ADD CONSTRAINT ck_providers_individual CHECK (account_type = 'business' OR team_size_band IS NULL);

-- The worker a business sends to a booking. One live row (pending or confirmed) per booking; earlier rows are history.
CREATE TABLE booking_workers (
  id              uuid PRIMARY KEY DEFAULT uuidv7(),
  booking_id      uuid NOT NULL REFERENCES bookings (id),
  worker_name     text NOT NULL CHECK (char_length(worker_name) BETWEEN 2 AND 100),
  worker_phone_e164 text NOT NULL CHECK (worker_phone_e164 ~ '^\+[1-9][0-9]{7,14}$'),
  status          text NOT NULL DEFAULT 'pending'
                    CHECK (status IN ('pending', 'confirmed', 'change_requested', 'replaced')),
  customer_note   text CHECK (char_length(customer_note) <= 300),   -- reason when asking for someone else
  assigned_by     uuid NOT NULL REFERENCES users (id),
  created_at      timestamptz NOT NULL DEFAULT now(),
  responded_at    timestamptz,
  CHECK (status <> 'pending' OR responded_at IS NULL),
  CHECK (status NOT IN ('confirmed', 'change_requested') OR responded_at IS NOT NULL)
);
CREATE UNIQUE INDEX ux_booking_workers_live ON booking_workers (booking_id) WHERE status IN ('pending', 'confirmed');
CREATE INDEX ix_booking_workers_booking ON booking_workers (booking_id, created_at);
CREATE INDEX ix_booking_workers_assigned_by ON booking_workers (assigned_by);

ALTER TABLE bookings
  ADD COLUMN start_code     text CHECK (start_code ~ '^[0-9]{4}$'),   -- business bookings, from confirmation to start
  ADD COLUMN start_attempts integer NOT NULL DEFAULT 0 CHECK (start_attempts >= 0);
```

- `evidence_types.category` gains `'business'`, with new optional rows `gst_certificate`, `udyam_certificate`,
  `shop_licence` (English names reviewed, Hindi drafts).
- New settings (group `provider`, money, public, default 0): `provider.business_fee.band_1_10_paise`,
  `…band_11_25_paise`, `…band_26_50_paise`, `…band_51_100_paise`, `…band_100_plus_paise`.
- Worker phone numbers are personal data of a third party: shown only to the booking's customer (while the booking
  is open), the business, and admins. Never logged, never on public pages. Kept with the booking under the same
  retention as bookings.
- No worker photo for now: it needs consent handling for a person who has no account (§8).

## 5. Rules (Domain/Application)

- `AccountTypes` (`individual`, `business`) and `TeamSizeBands` (`1_10` … `100_plus`) in `Domain/Providers`.
- `BookingWorkers` in `Domain/Bookings`: statuses, `MaxChangeRequests = 3`, and when assigning is allowed (status
  `confirmed`, the business account type, no live confirmed worker unless reassigning before start).
- `ProviderBookings.AcceptAsync`: a business booking also gets a `start_code`.
- `ProviderBookings.AssignWorkerAsync(bookingId, name, phone)`: business only; booking `confirmed`; marks the live
  row (if any) `replaced` and inserts a `pending` row. The business may also replace a worker on its own (for example
  the worker left) until the work starts. Notifies `booking.worker_assigned`.
- `CustomerBookings.RespondToWorkerAsync(bookingId, confirm, note)`: needs a `pending` worker. Confirm → `confirmed`
  (`booking.worker_confirmed` to the business). Ask for someone else → `change_requested`
  (`booking.worker_change_requested`); refused once 3 change requests have been made.
- `ProviderBookings.StartAsync(bookingId, code)`: for a business, the live worker must be `confirmed` and the code
  must match `start_code`. A wrong code counts an attempt; the 5th replaces the code and tells the customer
  (`booking.start_code_replaced`). On start, `start_code` is cleared.
- Cancel, decline and expiry clear `start_code`, as they do the completion code.

## 6. API (`/api/v1`)

| Method | Route | Who | Body |
|---|---|---|---|
| `PUT` | `/me/provider/profile` | provider | adds `accountType`, `teamSizeBand`, `acceptBusinessTerms` |
| `PUT` | `/bookings/{id}/worker` | provider (business) | `{ name, phone }` |
| `POST` | `/bookings/{id}/worker/answer` | customer | `{ confirm, note? }` |
| `POST` | `/bookings/{id}/start` | provider | `{ code }` (required for a business; the body stays optional for individuals) |
| `POST` | `/me/provider/account-type-request` | approved professional | `{ accountType, businessName?, teamSizeBand?, acceptBusinessTerms, note? }`; the latest request is in `GET /me/provider/onboarding` (`accountTypeRequest`) |
| `DELETE` | `/me/provider/account-type-request` | approved professional | withdraws the waiting request |
| `GET` | `/admin/account-type-requests?status=` | admin (`providers.manage`) | waiting (default, oldest first), approved, rejected, withdrawn |
| `POST` | `/admin/account-type-requests/{id}/decision` | admin (`providers.manage`) | `{ approve, reason? }`; reason required (5-500) to reject |
| `PUT` | `/admin/providers/{id}/account-type` | admin (`providers.manage`) | `{ accountType, businessName?, teamSizeBand?, termsConfirmed, reason }` |

Responses add:
- Provider profile / onboarding: `accountType`, `teamSizeBand`; onboarding state adds `businessFeePaise` for the band.
- Search items and public provider page: `accountType`, `teamSizeBand`.
- Booking detail: `providerAccountType`, `worker` (`name`, `phone`, `status`, `changeRequestsLeft`), `workerHistory`
  (provider and admin only), `startCode` (customer only, while confirmed with a confirmed worker).

New errors: `booking.not_business`, `booking.worker_invalid`, `booking.no_worker_waiting`,
`booking.worker_changes_used`, `booking.worker_note_invalid`, `booking.worker_not_confirmed`,
`booking.wrong_start_code`, `booking.start_code_replaced`, `provider.business_invalid`, `provider.account_type_locked`.

New notifications: `booking.worker_assigned` and `booking.start_code_replaced` (customer), `booking.worker_confirmed`
and `booking.worker_change_requested` (business).

## 7. Web

- `provider-onboarding`: account type choice in the profile step, business name required for a business, team size
  band, terms checkbox, business fee for the band.
- `bookings`:
  - provider booking page: *Assign worker* form (confirmed business bookings), the worker's status, and the start
    form with the code field for a business;
  - customer booking page: worker card with Confirm / Ask for someone else, and the start code panel.
- `search` / `providers` / `portfolio` public page: "Verified business" badge and team size.
- `notifications`: text for the 4 new notification types.
- `admin`: account type and band on the provider list and the application review, worker history on the booking page, "Business documents" category for document types.
- All text through next-intl, English and Hindi (Hindi drafts tracked as unreviewed).

## 8. Not in this build

- Manager logins for a business (more than one person managing the account).
- Worker photo, and a check that the worker's phone answers (OTP to the worker).
- Collecting the business fee (payments are deferred).
- An admin flag for a team size band that looks too small for the number of jobs.
- Different badges or ranking rules for businesses in search.

## 9. Open questions for the owner / investor

1. **Community rule (B3):** do workers of a business need to be Vishwakarma community members, or only the owner?
   Built as "owner only". Changing that would need worker verification, which this design avoids.
2. **Business fee:** amount per band and the period (monthly/yearly). Set in admin settings once decided.
3. **Business documents:** should GST / Udyam / shop licence be required? It's a data change in `evidence_types`.
4. **Responsibility terms:** the wording the business accepts needs legal review with the other legal drafts.

## 10. Visit charge per professional (decision 2026-12-25)

The investor asked for the visit charge to be set once per professional, not per service: it pays for the trip
(distance and time), which does not depend on the service.

- The professional sets one **visit charge** (empty: free visit) and optionally a **work amount above which it is not
  charged** when the customer books the work in the same visit. Set on the Services step / Services page
  (`PUT /me/provider/visit-fee`).
- It applies to **every booking**, whatever the service's pricing: fixed ₹600 with a ₹200 visit charge and ₹1,000
  waiver = ₹800; a ₹1,500 job = ₹1,500; inspection with no work booked = ₹200.
- Customers see it before booking: on the search card, the public profile and the booking screen, plus "If you don't
  book any work after the visit, you pay only the visit charge."
- "Per visit" is no longer a service price type. Migration `0039_provider_visit_charge.sql` turned per-visit services
  into "on inspection", set each professional's visit charge from their most common per-visit price, and sent them a
  notification (`provider.visit_fee_moved`) to check it.
- Bookings copy the charge when made, so changing it never alters an existing booking.
- **Changes after approval need an admin** (decision 2026-12-25), so a charge set low at onboarding cannot be raised
  unseen. Before approval the professional sets it freely; the admin sees it in the application. After approval the
  Services page shows the current charge and a **Request a change** form: new charge (or free), the waiver amount and a
  reason (5-500 characters). One request waits at a time and can be withdrawn. Admins answer in **Visit charge
  requests**, which shows the charge now beside the one asked for and the reason: approve (new bookings use it) or reject
  with a reason the professional sees. Notified and audited (`provider.visit_fee_request_approved` / `_rejected`, with the
  old and new charge). Table `visit_fee_requests` (migration `0040_visit_fee_requests.sql`) keeps the charge each
  request replaced.
- API: `PUT /me/provider/visit-fee` (before approval only; afterwards `provider.visit_fee_locked`),
  `POST`/`DELETE /me/provider/visit-fee-request` (latest in `GET /me/provider/onboarding` as `visitFeeRequest`),
  `GET /admin/visit-fee-requests?status=`, `POST /admin/visit-fee-requests/{id}/decision` `{ approve, reason? }`
  (permission `providers.manage`).
- Admins can also **change the charge directly** on the professional's admin page (Services section): new charge (or
  free), waiver amount and a reason the professional sees; notified and audited as `provider.visit_fee_changed` with
  the old and new charge. Refused while the professional has a request waiting (answer it instead):
  `PUT /admin/providers/{id}/visit-fee` `{ visitFeePaise, waivedAbovePaise?, reason }`.

