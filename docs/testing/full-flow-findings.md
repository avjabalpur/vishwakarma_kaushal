# Full application test (2026-12-30)

One run through the whole product on a new, empty database, every step through the screens, each person in their own
browser session (phones 320 to 390px wide for customers and professionals, desktop for admins). Every city started closed,
as in a real launch.

## What was tested

| Part | Steps |
|---|---|
| Super Admin | sign in; make someone an admin and take it back; create a limited role; joining fee, welcome kit, business fees, commission, support details |
| Admin | add a city; open one for everyone and one for registration only; choose its services; add a service and a document type; welcome offer; referral rewards; announcement; QR code |
| Professionals | register from the QR code (individual and business), with a referral code, in a city that is only registering; upload documents |
| Approval | refused before the fee is paid; fee received and waived; changes requested; rejected, then applied again; approved; PM Vishwakarma badge; welcome kit; referral reward paid |
| Customers | search, sign up while booking, address, book; day off not bookable; invite link |
| Bookings | decline, accept, other time suggested, price declined and accepted, extra work, updates, photos, worker confirmed, start code, payments, wrong and right completion code, reviews both ways, receipt, cancelled by customer, professional and admin |
| Money | welcome offer, referral credit, visit charge waiver, commission, overdue fee pauses bookings, payment resumes them |
| Admin work | complaint, hidden review, feedback, visit charge and account type requests, suspend, block, close and reopen a city |

The overdue fee was tested by moving the due dates back in the database.

## Found and fixed

| # | Level | Problem | Fix |
|---|---|---|---|
| E1 | Serious | A signed-out customer pressed Book, signed in and got a blank page | The sign-in form loads the next page in full |
| E2 | Medium | After the welcome steps a new customer lost the professional they had chosen | The booking page is remembered through the steps (`?next=`) |
| E3 | Medium | Approval waits for the joining fee, but the applicant was never told to pay, or how | Amount and payment details on the application page; notices when the fee is received or waived |
| E4 | Medium | A mistyped referral code was ignored without a word, so the reward was lost | Checked before the login code is sent (`auth.referral_unknown`) |
| E5 | Medium | Admins and professionals were sent to the customer welcome form after signing in and could not open My account | They get their account page, with links to their panels |
| E6 | Medium | Commission was entered in "basis points": typing 5 for 5% set 0.05% | Entered and shown in percent, with a confirmation (migration `0046` changes the texts) |
| E7 | Small | With a referral code filled in, the 6-digit code box was not selected | The two steps no longer share a field |
| E8 | Small | Professionals were not told that their welcome kit was sent | New notice |
| E9 | Small | "After inspection · After inspection", a double full stop after a suspension reason, "1 काम पूरे" | Texts corrected |

## Seen, not changed

- The audit log shows phone numbers instead of names, and the changes as raw data with internal ids.
- Someone blocked while using the site reads "Could not load bookings" until they sign in again, where the reason is shown.
- A business reads the joining fee on the first page and its business fee in the profile step. Whether it pays one or both is
  not decided (`docs/architecture/business-accounts.md`); the application page asks for the joining fee only.
- After a rejection the documents must be uploaded again; the earlier ones stay with the reviewers.
