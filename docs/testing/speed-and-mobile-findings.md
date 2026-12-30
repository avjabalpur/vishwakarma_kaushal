# Page speed and phone check (2026-12-30)

Production build on one computer. Speed: Lighthouse 13.9 with a mid-range phone (4x slower processor) and slow 4G. Phone
check: 53 pages (public, customer, professional, admin) at 320, 360, 412 and 768px, in English and Hindi, in Chrome's phone mode.
Not covered: the new customer welcome steps, open dialogs and menus, real phones, Safari, a hosted server, and lists with thousands of records.

## Speed

| | Good | Before | After |
|---|---|---|---|
| Main content (LCP) | under 2.5 s | not comparable: the footer was measured | 1.7 to 2.0 s |
| Reaction to a tap | under 200 ms | 16 to 136 ms | not measured again |
| Jumping while loading (CLS) | under 0.1 | up to 0.31 (phone), 0.47 (desktop) | 0 (Hindi services page 0.05) |
| Home page download | | 484 KB | 448 KB |

## Found and fixed

| # | Level | Problem | Fix |
|---|---|---|---|
| M1 | Medium | Professional, services and service pages: the footer showed first and was then pushed down | `<main>` is at least one screen high |
| M2 | Medium | Home page search box squashed on phones: fields 20px high | Fields keep 48px |
| M3 | Medium | Many buttons, filter chips and links only 20 to 36px high for a finger | About 44px on touch screens |
| M4 | Medium | Admin user and professional filters made iPhones zoom in (14px text) | 16px on touch screens |
| M5 | Medium | Admin users page scrolled sideways on a tablet | Filters wrap |
| M6 | Small | The sign-in form and its validation library were downloaded on every page | Only on the sign-in page |
| M7 | Small | The announcement banner arrived late and pushed the page down | Part of the ready-made HTML; stays away once dismissed |
| M8 | Small | Services by city: squeezed boxes and arrows | Keep their size; the number of professionals moved below the name |
| M9 | Small | Dashboards: one number per row, a long scroll | Two per row |
| M10 | Small | 320px: long names and category titles ran out of their box | Smaller name, tighter card |

## Seen, not changed

- The six-month table on the admin commission page scrolls sideways inside its card on a phone.
- The professional panel's title is cut off on phones ("Vishwakarma Kaushal Pr...").
