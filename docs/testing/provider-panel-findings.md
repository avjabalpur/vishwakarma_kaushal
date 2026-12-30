# Professional side: end-to-end test findings

Tested 2026-12-30. Method: Chrome driven by script (Playwright) at 320px to 1366px in English and Hindi, plus direct API calls for negative cases, on a temporary copy of the database.
Status: every finding in section 1 is **fixed and rechecked**. Section 2 lists the decisions that followed.

## 1. Findings (fixed)

| # | Severity | Finding | Fix |
|---|---|---|---|
| P1 | High | A professional blocked for unpaid fees could still get work by suggesting another time on a new request. | `ProviderBookings.NewWorkErrorAsync` covers accepting and suggesting on requests; work already accepted is unaffected |
| P2 | High | Profile and work photos kept their hidden data, including the GPS position where they were taken. | Stripped on upload; broken images are refused |
| P3 | Medium | An approved or suspended professional could "reapply" and open a new registration. | Only while the registration is not approved |
| P4 | Medium | Several requests at the same moment went past limits or gave a server error: start registration, submit, documents, portfolio projects and photos, daily feedback, visit charge and account type requests. | Row lock first, then count |
| P5 | Medium | A listed price of 0 or an absurdly large one was accepted. | ₹1 to ₹1,00,00,000 |
| P6 | Medium | A saved GPS point could be anywhere, and saving the profile without GPS erased it. | At most 100 km from the city centre; the saved point is kept while the city is unchanged |
| P7 | Medium | The registration page was up to 522px too wide on phones. | `onboarding-view.tsx`, `onboarding-stepper.tsx` |
| P8 | Low | Empty items in a service list, wrong dates and unstorable characters gave a server error (500). | 400 with a message |

The header fault N1 from the admin list was fixed too, with two related ones: the header was too wide at 768px, and the account menu was cut off on phones.

## 2. Decided and built (2026-12-30)

- A payment that would pass what the customer owes is refused.
- A suspended professional can open bookings and finish accepted work. The dashboard, services, profile and portfolio pages stay closed, and new work is refused.
- Documents replaced or removed during registration are kept, and reviewers can open them (migration `0045`). The website said documents are deleted 90 days after a decision, which was no longer true; the text is corrected.

## 3. Result

268 API checks pass. Every panel page was opened for an individual, a business and a suspended professional. Registration, panel forms and a full booking were clicked through in Chrome at 320px.
Not tested: real phones, screen readers, printing, SMS or push (not built).
