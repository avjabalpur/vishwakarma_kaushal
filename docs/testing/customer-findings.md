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
