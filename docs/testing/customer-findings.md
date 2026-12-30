# Customer side: end-to-end test findings

Tested 2026-12-30. Method: Chrome driven by script (Playwright) at 320, 768 and 1366px in English and Hindi, plus direct API calls for negative cases, on a temporary copy of the database.
Status: every finding below was fixed and rechecked on 2026-12-30.

## 1. Findings

| # | Severity | Finding | How to reproduce | Where |
|---|---|---|---|---|
| C1 (fixed) | High | **A "first booking only" offer can be used several times.** Four bookings sent at the same moment each got the discount. | Offer for 1 booking, new customer, 4 bookings at once. | `CustomerBookings.CreateAsync` (offer chosen before the transaction, no lock) |
| C2 (fixed) | High | **The limit on waiting requests does not work as set.** The admin setting "max open requests" (5) is never read; the code uses 10. Bookings sent together pass even that (18 waiting). | Send 14 bookings at once. | `CustomerBookings.MaxOpenRequests` |
| C3 (fixed) | High | **The API lets a new account book without accepting the terms.** The website asks first, the API does not check. | Sign in, add an address, book through the API. | `CustomerBookings.CreateAsync` |
| C4 (fixed) | Medium | **Customers cannot change or delete a saved address.** The API supports it, no page offers it. After 10 addresses they cannot add another. | Book page: only "Add another address". | web, `features/addresses` |
| C5 (fixed) | Medium | Adding several addresses at the same moment gives server errors (500) and can pass the limit of 10 (11 saved). | 14 addresses at once. | `AddressBook.CreateAsync` |
| C6 (fixed) | Medium | The list of professionals is 41px too wide on a 320px phone (33px in Hindi). | Service page with a city. | `provider-results.tsx` (`grid-cols-1` missing) |
| C7 (fixed) | Low | The same request sent three times makes three bookings with the same professional, service and time. | 3 identical bookings at once. | `CustomerBookings.CreateAsync` |
| C8 (fixed) | Low | The address name shows as "home", untranslated, in the booking form (also in Hindi). | Book page. | `book-service.tsx` |
| C9 (fixed) | Low | A cancelled booking says "The phone number is shared once the booking is confirmed". | Open a cancelled booking. | `booking-detail.tsx` |
| C10 (fixed) | Low | An unknown professional's page answers 200 instead of 404. (Search engines were already told not to keep it.) | `/professionals/abc` | `professionals/[id]/page.tsx` |
| C11 (fixed) | Low | A signed-in person who opens the sign-in page sees the form again. | `/login` while signed in. | `(auth)/login/page.tsx` |
| C12 (fixed) | Low | After signing in from "Past bookings" the "Open" tab is shown. | `/customer/bookings?past=true` signed out. | sign-in `next` address |

### How they were fixed

- C1, C2, C3, C7: a booking first locks the customer, then checks onboarding, the same waiting request (service, address, date and a shared time), the limit from Settings (`customer.max_open_requests`) and the offer.
- C4: new page `/account/addresses`, linked from My account. C5: changes to one person's addresses happen one at a time.
- C10: `proxy.ts` asks the API before the page starts, because Next sends status 200 before the page can check.
- C6, C8, C9, C11, C12: small web changes.

## 2. What works

- Sign-in, wrong codes, onboarding, address checks, search, filters and sorting.
- Booking, cancelling, suggested times, extra work, workers of a business (3 changes at most), payments and disputes, completion code, review, receipt, problem report.
- Two actions at the same moment on one booking (accept, cancel and start, report a problem): only one counts.
- Another customer's booking, address, photo and notification cannot be opened or changed. Phone numbers are hidden before confirmation and after cancelling.
- Offers and invite credit are used once when bookings are made one after another.
- Settings, feedback (daily limit holds), notifications, sign out everywhere, blocked account.
- Every customer page in both languages, without missing texts or script errors.

Not tested: real phones, screen readers, printing, SMS or push (not built).

## 3. Page review (2026-12-30)

Every customer page and booking state, checked on screen in English and Hindi at 360px, and measured in English at 1366px. **All 12 are fixed and rechecked (2026-12-30).**

| # | Severity | Finding |
|---|---|---|
| R1 | High | Service search finds nothing for "plumber", "electrician", "welder", "barhai" or the misspelling "carpanter". It only matches the names of services, while the search box itself suggests "electrician". |
| R2 | High | When the API is down, a signed-in customer is sent to the sign-in page from the account, addresses and booking form pages. Professional and booking pages say "Not found"; notifications show an untranslated technical error page. |
| R3 | Medium | A customer is called "the customer" on their own booking ("The customer has until … to answer", "Waiting for the customer", "Confirmed by the customer", "Cancelled by the customer"). |
| R4 | Medium | After the professional suggests another time, the badge still says "Waiting for the professional" and the text says the professional will answer. It is the customer's turn. |
| R5 | Medium | Contrast is below the 4.5:1 accessibility minimum: green text and badges (3.1 to 3.3), orange section labels (3.0), red badges (4.4), some grey text (4.1). |
| R6 | Medium | No `robots.txt`, `sitemap.xml`, canonical address, English/Hindi page links or sharing preview (Open Graph) for search engines and WhatsApp. |
| R7 | Medium | The home page shows four demo professionals with invented ratings. They are labelled, but must be replaced or hidden before launch. |
| R8 | Medium | A business is listed under its business name, but the booking pages and My bookings lead with the owner's name. |
| R9 | Low | On phones the customer's own name is cut to "An…" on My account. |
| R10 | Low | "Send booking request" stays grey without saying that a time must be chosen. |
| R11 | Low | Closing the phone menu with Escape loses the keyboard position. |
| R12 | Low | Small display faults: the footer offers "Sign in" to signed-in people; the clock icon beside the answer deadline shrinks to a dot; an empty Photos card or "—"; the receipt's "− ₹300" breaks over two lines; Progress does not show a cancellation or refusal; the not-found page has no main heading. |

### How they were fixed

- **R1:** the search knows who does the work, everyday names, Hindi in both scripts and small typing mistakes. The words are in `frontend/web/features/services/data/search-words.ts`; the Hindi ones are drafts.
- **R2:** when the API cannot answer, pages say so with "Try again" (`error.tsx` in every area). "Not found" and the sign-in page appear only when the API said so. An API error is no longer remembered as an empty service list.
- **R3, R4:** customers read their own wording ("Waiting for your answer"); professionals and admins keep theirs.
- **R5:** darker text colours (`--color-*-strong` in `globals.css`); the axe check finds nothing on any customer page.
- **R6:** `robots.txt`, `sitemap.xml`, canonical and language links, and sharing pictures in both languages. Professionals' pages are not in the site map: the API has no public list of them.
- **R7:** the home page shows up to 4 real approved professionals who can be booked, best rated first (`GET /api/v1/providers/featured`). The section is hidden while there are none. The demo profiles are deleted.
- **R8:** a business is called by its business name everywhere a customer sees it, with the owner below.
- **R9 to R12:** fixed as described; Progress now also shows when a booking was declined or cancelled.
