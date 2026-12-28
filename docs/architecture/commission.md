# Platform commission (running balance per professional)

Status: **decisions taken 2026-12-27; built (API and web)** on branch `feat/business-accounts` (migration `0042_commission.sql`),
which it depends on (account types, welcome offers and booking credit).
It sits alongside `database-design.md`, `backend-api-architecture.md` and `web-architecture.md`. When this ships, the
decisions below move into those documents, and `CLAUDE.md` §9 no longer lists the commission percentage as undecided
(the rates stay admin settings, never code).

## 1. Problem

Customers pay professionals directly (cash, UPI, bank transfer). The platform earns a percentage of each completed
booking, so the money is with the professional and the platform has to collect its share from them. The platform also
owes professionals the discounts it funds (welcome offers, referral credit). Today neither side is tracked.

## 2. Decisions

| # | Decision |
|---|---|
| C1 | **Rate by account type:** individual professionals **5%**, business accounts (team size) **4%**. **Minimum ₹20, maximum ₹2,000** per booking. All four are admin settings (§4.1), so they change without a code change; every change is audited. |
| C2 | **Base = the work amount**: the booking total **without the visit charge**, and **before** platform-funded discounts. A booking with only a visit charge (inspection, then no work) has **no commission**. |
| C3 | **Charged when the booking is completed.** The rate, base, minimum/maximum used and the result are **stored on the booking** at that moment, so later rate changes never alter past bookings. Cancelled and expired bookings have no commission. |
| C4 | **The platform funds welcome offers and referral credit.** The customer pays the discounted amount; the discount is **credited to the professional's balance** at completion. The commission is still worked out on the full (undiscounted) work amount (C2). |
| C5 | **Running balance per professional** (no prepaid wallet, no gateway yet): commission adds to what the professional owes, credits and payments reduce it. The professional pays the platform by UPI / bank transfer / cash; an **admin records** each payment. |
| C6 | **Due 3 days after completion** (30 until 2026-12-29, migration `0043`; commission charged before then keeps its due date). **One warning** before the oldest unpaid amount falls due ("Pay ₹X by 31 Jan, or you won't get new bookings"). If an amount is still unpaid after its due date, the professional is **blocked from new bookings** (§5.3) until the overdue amount is paid. Work already accepted continues. |
| C7 | The ledger is **append-only**: entries are never edited or deleted. Corrections are new entries (waiver, adjustment, reversal) with a reason, by an admin, audited. |
| C8 | Professionals see the platform fee **before accepting** a booking and on every booking after completion, plus their balance and statement in the professional panel. |

## 3. Worked examples

Individual professional (5%), work ₹5,000, visit charge ₹200:

| | |
|---|---|
| Base (work, no visit charge) | ₹5,000 |
| Commission 5% | **₹250** owed to the platform |
| Customer pays the professional | ₹5,200 |

Same booking with a ₹300 welcome offer:

| | |
|---|---|
| Customer pays the professional | ₹4,900 (₹5,200 − ₹300) |
| Commission (on the full ₹5,000) | ₹250 owed |
| Offer credit (platform funds it) | ₹300 credited |
| **Net for this booking** | **platform owes the professional ₹50** |

Business account (4%): work ₹80,000 gives 4% = ₹3,200, capped at the **₹2,000** maximum. Work ₹300 gives 4% = ₹12,
raised to the **₹20** minimum. The commission never exceeds the base (work ₹15 gives ₹15).

Rounding: to the nearest rupee, half up.

## 4. Data model (migration `0042_commission.sql`)

### 4.1 Settings (`app_settings`, group `provider`)

| Key | Type | Default | Limits |
|---|---|---|---|
| `commission.rate_individual_bps` | integer (basis points, 500 = 5.00%) | 500 | 0–3000 |
| `commission.rate_business_bps` | integer | 400 | 0–3000 |
| `commission.min_paise` | money | ₹20 | 0–₹10,000 |
| `commission.max_paise` | money | ₹2,000 | 0–₹10,00,000 |
| `commission.due_days` | integer | 3 | 1–120 |
| `commission.warning_days` | integer (days before the due date) | 1 | 1–30 |

Basis points avoid decimals in settings (the settings table holds whole numbers). Labels in English and Hindi drafts.

### 4.2 Tables

- **`booking_commissions`**: one row per completed booking with a commission. `booking_id` (unique), `provider_id`,
  `base_paise`, `rate_bps`, `min_paise`, `max_paise`, `amount_paise`, `account_type`, `due_on` (date),
  `created_at`. A copy of what was applied (C3).
- **`provider_ledger`**: append-only (C7). `id`, `provider_id`, `kind`, `amount_paise` (positive = the professional
  owes the platform, negative = the platform owes the professional), `booking_id` (nullable), `due_on` (for
  commission), `reason`, `reference` (e.g. UPI transaction id), `method` (for payments), `recorded_by`, `created_at`.
  Kinds:
  - `commission` (+): at completion.
  - `offer_credit` (−) and `referral_credit` (−): at completion, from the booking's offer discount and credit used.
  - `payment` (−): the professional paid the platform; recorded by an admin.
  - `payout` (+): the platform paid the professional; at most what the platform owes them (a negative balance), e.g.
    offer credits larger than commission.
  - `waiver` (−), `adjustment` (±), `reversal` (∓ of an earlier entry): admin corrections, reason required.
  Indexes: `(provider_id, created_at)`, `booking_id`, `recorded_by`.
- The **balance** is the sum of a professional's entries. Kept as a column on `providers` (`balance_paise`), updated
  in the same transaction as each entry, so lists and the block check stay cheap. A check job can compare it with the
  sum.

No GST columns yet (§8).

## 5. Rules (Application)

### 5.1 At completion (inside the existing completion transaction)
1. `base = total − visit charge`. If `base ≤ 0`: no commission.
2. `rate` from the professional's account type at that moment.
3. `amount = clamp(round(base × rate / 10000), min, max)`, and never more than `base`.
4. Insert `booking_commissions` + ledger `commission` with `due_on = completion date + due_days`.
5. If the booking has an offer discount or used credit: ledger `offer_credit` / `referral_credit` for those amounts.
6. Update `providers.balance_paise`. Completion fails as a whole if any step fails.

### 5.2 Overdue amount (paid oldest first)
Payments and credits pay off the **oldest** amounts first. So:

`overdue = max(0, balance − sum of commission entries not yet due)`

A professional with `overdue > 0` is **blocked**. Paying at least the overdue amount unblocks them at once; no admin
step is needed.

### 5.3 What "blocked" means
- Not shown in public search, and new booking requests to them are refused ("This professional isn't taking bookings
  right now").
- They can't accept requests that are still waiting.
- Work already accepted (confirmed, in progress) continues: updates, quotations, payments, completion.
- The professional panel shows a banner: amount overdue and how to pay.
- Admins see "Blocked: payment overdue" on the professional.

### 5.4 The warning (one per amount falling due)
A daily background job (same pattern as `BookingExpiryJob`) sends **one** in-app notification
(`commission.payment_due`) when the oldest unpaid commission is `warning_days` from its due date: amount and date.
It records that the warning was sent, so it is never repeated for that due date. When the block starts, the
professional gets `commission.blocked`; when they pay, `commission.unblocked`.

### 5.5 Corrections
- **Complaint upheld or booking refunded after completion:** an admin adds a `reversal` of the commission (and of the
  offer credit, if the discount no longer applies). Reason required.
- **Waivers** (e.g. a launch goodwill gesture): `waiver` with a reason.
- All are audited (`provider.ledger_entry_added`) with permission `commission.manage`, and the professional is told
  (`commission.entry_added`).
- A positive adjustment and anything not covered by commission that is not yet due counts as **due at once**, so it can
  block the professional straight away. Admins should prefer a waiver or reversal where possible.

## 6. API (`/api/v1`)

| Method | Path | Who | What |
|---|---|---|---|
| GET | `/me/provider/commission` | professional | Balance, overdue, next amount and due date, blocked flag, the rule in force, how to pay. |
| GET | `/me/provider/commission/entries` | professional | Ledger entries, newest first; search (booking code, reason, reference) and sort (createdAt, amount). |
| GET | `/admin/commission` | `commission.view` | Professionals with a balance or a block, most overdue first; filter owed / overdue / blocked / credit; search; sort (balance, overdue, name, blockedAt). |
| GET | `/admin/commission/totals` | `commission.view` | Owed by professionals, owed to them, overdue, blocked count. |
| GET | `/admin/commission/months` | `commission.view` | Per month (India time, default 6): bookings charged, work value, commission, credits, collected, paid out, waived. |
| GET | `/admin/providers/{id}/commission` | `commission.view` | One professional's balance, overdue, next due, block and rule. |
| GET | `/admin/providers/{id}/commission/entries` | `commission.view` | Their ledger, with who recorded each entry. |
| POST | `/admin/providers/{id}/commission/payments` | `commission.manage` | Payment received (amount, method, reference, date, note). Unblocks at once when nothing is overdue. |
| POST | `/admin/providers/{id}/commission/payouts` | `commission.manage` | Money paid to the professional, at most what the platform owes. |
| POST | `/admin/providers/{id}/commission/corrections` | `commission.manage` | Waiver, adjustment or reversal, with a reason. |

The booking detail gains the commission (amount, rate, credits) for the professional and admins, never the customer.
The booking request screen shows the professional "Platform fee 5% (min ₹20, max ₹2,000)".

New permissions `commission.view` and `commission.manage` (migration rows, granted to the admin role).

## 7. Web

Feature `features/commission/` (server components, Server Actions for infinite scroll).

**Professional panel**
- **Payments to the platform** (`/provider/payments`): you owe (or "The platform owes you"), overdue, next amount and
  due date, how to pay (`commission.payment_instructions`, with a fallback text while it is empty), the fee rule, and
  the entries with search, sort and infinite scroll. Admin names are never shown.
- Banner across the panel while blocked, or from `commission.warning_days` before the next amount is due.
- On each booking (professional only, never the customer): the fee rule while open; after completion the fee charged
  ("4% of ₹4,800"), offer and referral credits, due date and a link to the payments page.
- Notifications `commission.payment_due`, `.blocked`, `.unblocked`, `.entry_added` open the payments page.

**Admin**
- **Commission** (`/admin/commission`, `commission.view`, menu "Bookings & reviews"): totals (owed, overdue, paused,
  owed to professionals), the last six months, and professionals with a balance or a block (filter owed / overdue /
  paused / we owe, search, sort), most overdue first.
- **One professional** (`/admin/commission/{providerId}`, also linked from the professional's admin page): figures,
  rule, record payment, record payout (only while the platform owes them), correct (waive, add, take off), and the
  ledger with who recorded each entry and a Reverse action per entry (`commission.manage`).
- Admin booking detail: the platform fee, linking to the professional's ledger.
- **Settings → Professionals**: the commission settings (already listed there from the migration).
- Dashboard tiles: not added; the Commission page carries the totals.

## 8. Not in this build
- **GST on the commission**, and marketplace tax rules in India (GST TCS, income tax TDS under section 194-O).
  These need a CA's advice before launch; the ledger can add tax entries later without changing past ones.
- Online collection (payment gateway, automatic split). The gateway is still undecided (`CLAUDE.md` §9).
- Per-professional or per-trade rates. Can be added later as rules that take priority over the account-type rate.
- Recording the customer's payment at completion (discussed 2026-12-26 and parked). Commission uses the agreed total,
  so it does not depend on it.
- Statements as PDF / email.

## 9. Open questions
1. **Terms of use:** the commission and the block rule need a clause, reviewed by a lawyer before launch.
2. **How professionals pay:** the platform's UPI ID / bank account to show (an admin setting, empty until given).
3. **Payouts:** when the platform owes a professional (credits larger than commission), pay out monthly, or only keep
   it as credit against future commission?
4. **Existing completed bookings** before launch: no commission (recommended), or charge them?
5. **Who funds an offer if a professional runs their own discount** in future: today all offers are the platform's.
