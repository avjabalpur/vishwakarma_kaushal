# Admin panel: end-to-end test findings

Tested 2026-12-29 on a new database, commit `0f8d015`, web on `localhost:3000`, API on `localhost:5193`.
Method: real Chrome driven by script (Playwright), plus direct API calls for negative cases.
Status: every finding below was fixed on 2026-12-29 (H1, M6 and L1 with the Super Admin role, migration `0044`), except N1, which was found while checking the fixes and is **open**.

## 1. Findings

### High

| # | Finding | How to reproduce | Where |
|---|---|---|---|
| H1 (fixed) | **An admin who can only manage roles can make themselves full Administrator.** They can also add any permission to their own role. | Role with `users.view` + `users.roles.manage` → open own user page → tick Administrator → Save roles → "Saved"; Settings then opens. | `AdminUserCommands.SetRolesAsync`, `AdminRoleCommands.SetPermissionsAsync` and probably `CreateAsync` (same missing check; not tried). Suggested rule: nobody can grant a permission they do not hold. |

### Medium

| # | Finding | How to reproduce | Where |
|---|---|---|---|
| M1 (fixed) | **Booking search and status filter only look in the open tab (Current by default).** Finished bookings look as if they do not exist. | Bookings → search the code of a completed booking → "No bookings match". Status = Completed on Current is always empty. | `admin-booking-filter.tsx`, `admin/bookings/page.tsx` |
| M2 (fixed) | **The audit log does not show who or what was changed.** `user.blocked` shows only the admin, not the blocked user. | Block a user → Audit log. | `audit-items.tsx` (the API has `EntityId`) |
| M3 (fixed) | **Any edit removes the "Hindi draft" mark**, even if only the sort order changed, so unreviewed Hindi counts as reviewed. Seen on services; cities and document types have the same API rule. | Services → change a sort order → Save. | `HindiReviewed = input.NameHi is not null …` in `AdminCategoryCommands`, `AdminRegionCommands`, `AdminEvidenceTypeCommands` |
| M4 (fixed) | **Contradicting settings are accepted:** minimum commission above the maximum (API), reminder 30 days before a 3-day due date (screen). | Settings → Reminder before the due date = 30 → Saved. | `AppSettingCommands` |
| M5 (fixed) | **Support email and phone accept any text** and are shown on the website. | Support email = `not-an-email` → Saved. | `AppSettingCommands.Normalize` |
| M6 (fixed) | **Limited admins see controls they may not use:** role checkboxes and Save roles, and the full Roles page with Create / Save / Delete. The API refuses the change. | Sign in with only `users.view`. | `user-detail.tsx`, `roles-manager.tsx` |

### Low

| # | Finding | Where |
|---|---|---|
| L1 (fixed) | API returns 500 instead of 400 for `null` inside `roles` or `permissions`. | `AdminRoleCommands.Normalize`, `AdminUserCommands.SetRolesAsync` |
| L2 (fixed) | All 10 admin lists tested return 500 for a very large `page` (integer overflow) and for a NUL character (`%00`) in `search`. | `PageRequest.Skip` in `Paging.cs`; list search |
| L3 (fixed) | No limits on service sort order (negative, 2147483647) or icon (5,000 characters), role code (300) or role description (5,000). | `AdminCategoryCommands`, `AdminRoleCommands` |
| L4 (fixed) | A service sort order that is not a number (`abc`) is silently saved as 0. | `categories-manager.tsx` |
| L5 (fixed) | An unknown user, professional or application says "You don't have permission to see this" instead of "not found". | `user-detail.tsx`, `provider-detail.tsx`, `application-review.tsx` |
| L6 (fixed) | An unknown booking, or a wrong admin address, shows a plain unbranded English 404 with no menu. There is no `not-found.tsx`. | `app/[locale]` |
| L7 (fixed) | At 320px the Professionals page scrolls sideways by 40px (the filter leaves its card) and the Audit log by 18px. | `providers-filter.tsx`, audit list |
| L8 (fixed) | Delete role acts at once with no confirmation; so does Block account. | `roles-manager.tsx`, `user-status-actions.tsx` |
| L9 (fixed) | Joining fee can be recorded as "received" with ₹0 or dated 1900. | `AdminProviderCommands.RecordJoiningFeeAsync` |
| L10 (fixed) | A welcome kit can be recorded for a rejected professional (API). | `AdminProviderCommands.RecordWelcomeKitAsync` |
| L11 (fixed) | Verification documents are served without `X-Content-Type-Options: nosniff`; other photos have it. | `VerificationEndpoints.OpenDocumentAsync` |
| L12 (fixed) | In Settings, ₹500.55 is confirmed as "₹501". | `settings-manager.tsx` |

### Text and translation

| # | Finding |
|---|---|
| T1 (fixed) | Referral rules still say "This starts when customer bookings go live"; bookings are live. |
| T2 (fixed) | "1 users" on the Roles page. |
| T3 (fixed) | Raw codes `feedback.create` and `commission.view` in a user's permission list. |
| T4 (fixed) | Role names and descriptions stay in English in Hindi. |
| T5 (fixed) | Leaving a service name empty gives an error about the slug, which cannot be edited there. |
| T6 (fixed) | QR last scan shows "Dec 29, 2026"; everywhere else is "29 Dec 2026". |
| T7 (fixed) | The dashboard browser title ends in "Vishwakarma Kaushal"; other pages end in "Admin panel". |

### Found while checking the fixes

| # | Finding | Where |
|---|---|---|
| N1 | On the public website at 320px, the header is 31px too wide for a signed-in person, so the page scrolls sideways. Signed out it fits. | `site-header.tsx` |

### Rules added with the fixes

- Service order is 0 to 10000 and the icon name up to 60 characters; role code and name up to 60, role description up to 500.
- A received joining fee must be above ₹0 (use "waived" otherwise). Joining fee and welcome kit dates start at 1 January 2026.
- A welcome kit can only be recorded while the professional is approved.
- Amounts show paise everywhere when there are any (₹500.55); whole rupees look as before.
- Text with a NUL character gets a 400 anywhere in the API.
- Addresses with a dot (`/file.txt`) still show the plain 404, because they are treated as files.

## 2. What passed

| Area | Checked |
|---|---|
| Sign-in | Wrong phone and wrong code refused, session renewed after the access token is lost, sign-out, return to the requested page |
| Access | All 87 admin endpoints: 401 signed out, 403 for a customer. Admin pages closed to customers |
| Pages | All 22 list pages load on desktop, at 320px and in Hindi, with no console errors |
| Verification | Start review, view document, approve, reject, request changes; repeat decisions refused |
| Professionals | Search, filters, suspend and reactivate, PM Vishwakarma confirmation, account type and visit charge requests (approve and reject) |
| Joining fee, welcome kit, portfolio | Record and clear, hide and restore (API only) |
| Catalog | Service edit, duplicate and invalid values refused, city hide and live, empty city services refused, Aadhaar cannot be made optional |
| Marketing | Announcement, QR code and scan count, welcome offer, referral rule; outside links, bad dates and bad amounts refused |
| Bookings | List, detail, history, cancel with reason; a completed booking cannot be cancelled |
| Commission | 5% fee, ₹300 offer credit, adjustment, waiver, reversal, payout limit; four payouts at the same moment paid only once |
| Complaints, reviews, feedback | Resolve, hide and publish again, answer; missing notes refused |
| Users and roles | Block signs out at once and hides the professional from search, unblock, own account protected, role in use cannot be deleted |
| Safety | HTML and script text in names, reviews and announcements is shown as text |

## 3. Not tested

- Overdue commission blocking a professional, and its reminder (needs the 3-day due date to pass).
- Paying a referral reward (needs a qualified referral).
- Joining fee required before approval, switched on.
- Professional photo removal, saving a changed city service list, adding a new city, trade or document type.
- Long lists that load more on scroll, two admins editing on screen at once, screen readers, other browsers.

## 4. Test data left in the database

- Users `+91 90000 00001`, `00002`, `00011` to `00015` and `00021`; names start with "QA" (`00021` has no name).
- 5 bookings, with complaints, reviews, feedback and ledger entries.
- "QA" announcement, offer and QR code, all switched off.
- The trade "Welding & Fabrication" lost its Hindi draft mark because of M3; its Hindi name still needs review.
- Settings are back to their defaults, all cities are live and the test role is deleted.
