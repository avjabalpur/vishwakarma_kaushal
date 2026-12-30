# Web Frontend Architecture

**Status:** Draft for discussion  
**Last updated:** 2026-12-05  
**Applies to:** `frontend/web/` (Next.js 16 application)

This document explains how the Vishwakarma Kaushal web application is designed: how it renders pages, how code is organised, how it talks to the backend, and the conventions every screen follows. `CLAUDE.md` holds the short rules; this document holds the reasoning and detail. The backend side is described in [`backend-api-architecture.md`](./backend-api-architecture.md).

> **Version note:** Next.js 16 changed several APIs compared with older versions. Code samples here show the intended design. Before implementing, check the guides bundled with the installed version in `frontend/web/node_modules/next/dist/docs/`, and update this document if an API differs.

---

## Contents

1. [Goals](#1-goals)
2. [System context](#2-system-context)
3. [Architecture overview](#3-architecture-overview)
4. [Rendering strategy](#4-rendering-strategy)
5. [Routing and areas](#5-routing-and-areas)
6. [Folder structure](#6-folder-structure)
7. [Layering and dependency rules](#7-layering-and-dependency-rules)
8. [Talking to the backend](#8-talking-to-the-backend)
9. [Authentication and route protection](#9-authentication-and-route-protection)
10. [State management](#10-state-management)
11. [Forms and validation](#11-forms-and-validation)
12. [File uploads](#12-file-uploads)
13. [Design system and components](#13-design-system-and-components)
14. [Internationalization (English and Hindi)](#14-internationalization-english-and-hindi)
15. [Error, loading and empty states](#15-error-loading-and-empty-states)
16. [Demo data](#16-demo-data)
17. [Performance](#17-performance)
18. [SEO and PWA](#18-seo-and-pwa)
19. [Security](#19-security)
20. [Testing strategy](#20-testing-strategy)
21. [Configuration and environments](#21-configuration-and-environments)
22. [Coding conventions](#22-coding-conventions)
23. [Open decisions](#23-open-decisions)
24. [Standards this design follows](#24-standards-this-design-follows)

---

## 1. Goals

| Goal | What it means in practice |
|---|---|
| **Fast on low-cost Android phones and slow networks** | Server rendering by default, very little JavaScript sent to the browser, optimised images and fonts |
| **Simple for first-time internet users** | Large touch targets, clear steps, Hindi from day one, few screens per task |
| **Secure** | Login tokens live in `httpOnly` cookies that browser JavaScript can never read; private documents never have public URLs |
| **Found on Google** | Public pages are server-rendered with proper metadata, so "carpenter near me" searches can find them |
| **One app, four audiences** | Public visitors, customers, providers and admins share one codebase, separated by routes and layouts |
| **Ready for mobile** | Types, validation schemas and translations are written so the future Expo app can reuse them |

**Non-goals (for now):** micro-frontends, a separate admin app, offline-first behaviour, client-side global state libraries.

---

## 2. System context

```mermaid
flowchart LR
    B([Browser<br/>customer / provider / admin])

    subgraph Next["Next.js server (frontend/web/), rendering only"]
        RSC[Server Components<br/>render pages]
        SA[Server Actions<br/>form submissions]
        PX[proxy.ts<br/>locale + auth redirect]
    end

    API[".NET Minimal API<br/>api.vishwakarmakaushal.com<br/>owns login, issues JWT cookies"]
    S3[(S3 private bucket)]

    B -->|HTML / RSC payload| PX
    PX --> RSC
    B -->|form submit| SA
    B -->|"login, TanStack Query<br/>(credentials: include)"| API
    RSC -->|access token as Bearer| API
    SA -->|access token as Bearer| API
    B -->|presigned PUT/GET| S3
```

- **The .NET API owns authentication.** It issues JWT access and refresh tokens and, for the website, stores them in `httpOnly` cookies for the whole `vishwakarmakaushal.com` site. Browser JavaScript can never read them.
- **The Next.js server only renders.** When it renders a personal page or runs a Server Action, it passes the incoming access token to the API as a Bearer token. Its only auth logic is refreshing an expired access token in `proxy.ts` before rendering (section 9).
- **Interactive client code calls the API directly** with `credentials: "include"` (see [section 8](#8-talking-to-the-backend)).
- File upload and download use **short-lived presigned S3 URLs** issued by the API, so large files don't pass through either server.

> **Decisions (2026-12-05):** an earlier draft used Next.js as a Backend-for-Frontend (BFF) that held tokens; it was replaced by API-owned cookies. Authentication then moved to **JWT for both web and mobile**, with the website's tokens kept in `httpOnly` cookies.

---

## 3. Architecture overview

The web app uses a **feature-based architecture** with clear layers. It follows the same idea as the backend's Clean Architecture: **pages depend on features, features depend on shared building blocks, and shared building blocks depend on nothing app-specific.**

```mermaid
flowchart TB
    APP["<b>app/</b><br/>routes, layouts, metadata<br/>(thin: compose features)"]
    FEAT["<b>features/</b><br/>home, services, providers,<br/>onboarding, admin-verification …"]
    SHARED["<b>components/</b> (ui, layout, shared)<br/><b>hooks/</b> · <b>lib/</b>"]
    SVC["<b>services/api/</b><br/>typed API clients<br/>(server, public, browser)"]
    CFG["<b>config/</b> · <b>types/</b> · <b>i18n/</b>"]

    APP --> FEAT
    APP --> SHARED
    FEAT --> SHARED
    FEAT --> SVC
    SVC --> CFG
    SHARED --> CFG
```

| Layer | Responsibility | Example |
|---|---|---|
| `app/` | URL structure, layouts, page metadata, choosing which feature components to show | `app/[locale]/(public)/page.tsx` renders the homepage sections |
| `features/` | Everything specific to one product area: its components, data loading, schemas, types | `features/onboarding/` has the step forms, schemas and server actions |
| `components/` | Reusable building blocks with no product knowledge | `Button`, `Input`, `SiteHeader` |
| `services/api/` | The only code that calls the .NET API | `(await getServerApi()).GET("/providers/me")` |
| `lib/`, `hooks/` | Small generic helpers | `cn()`, `formatPaise()`, `useMediaQuery()` |
| `config/`, `types/`, `i18n/` | App-wide settings, shared types, translation setup | validated env vars, locale list |

---

## 4. Rendering strategy

Next.js 16 can render each part of a page differently. We choose per area:

| Area | Rendering | Why |
|---|---|---|
| **Public pages** (home, categories, about, legal) | Static / cached on the server (`"use cache"` with Cache Components) | Fast, cheap to serve, best for SEO |
| **Public provider listings and profiles** | Server-rendered, cached for a short time and invalidated by tag when a profile changes | Fresh enough, still fast, indexable |
| **Search with filters** | Server-rendered shell + streamed results (`<Suspense>`); filters stored in the URL | Shareable URLs, works without JavaScript for the first view |
| **Customer / provider / admin areas** | Dynamic, per-request, never cached across users | Personal data |
| **Highly interactive widgets** (onboarding steps, admin review queue) | Client Components inside server-rendered pages | Interactivity only where needed |

### Server vs Client Components

```mermaid
flowchart LR
    Q{Does this component need<br/>state, effects, event handlers,<br/>or browser APIs?}
    Q -->|No| S[Server Component<br/>default, zero JS sent]
    Q -->|Yes| C["Client Component<br/>'use client', keep it small"]
```

Rules:
- **Server Components by default.** A page is a Server Component that fetches data and composes smaller pieces.
- Add `"use client"` only to the **smallest interactive leaf**, such as a menu toggle, not the whole section.
- Pass server-fetched data into Client Components as **props**, rather than refetching it in the browser.
- Never import server-only code (API client, secrets) into a Client Component. The `server-only` package makes this a build error.

### Caching (Cache Components)

The app enables Next.js 16 **Cache Components** (`cacheComponents: true`). Caching is **opt-in and explicit**:

```tsx
// features/services/queries/get-service-categories.ts
import "server-only";
import { cacheLife, cacheTag } from "next/cache";
import { publicApi } from "@/services/api/public-client";

export async function getServiceCategories(locale: Locale): Promise<ServiceCategory[]> {
  "use cache";
  cacheLife("hours");
  cacheTag("service-categories");
  const { data } = await publicApi.GET("/service-categories");
  return (data ?? []).map((c) => ({ slug: c.slug, name: locale === "hi" ? c.nameHi : c.nameEn, icon: c.icon }));
}
```

- Anything **user-specific is never cached** in a shared cache. Cached functions use `publicApi` (`services/api/public-client.ts`), a server client that sends no cookies, so a cached result can never contain one user's data.
- When data changes through the website, the Server Action refreshes the affected tag (`updateTag` / `revalidateTag`, e.g. `service-categories`, `provider:{id}`).
- Data can also change **outside** the website (mobile app, admin scripts). So every cached public read has a **bounded lifetime** (`cacheLife`) as a safety net. Later, the API can call a secured revalidation endpoint on the web app when a public record changes.
- **Running several web servers:** the default Cache Components cache lives in each server's memory. With more than one instance, configure a shared cache handler (e.g. Redis) or use a host that provides one, so instances don't serve different versions. This is part of the hosting decision.

---

## 5. Routing and areas

All routes sit under a `[locale]` segment so every page exists in English and Hindi.

```text
/                                   → home (English, default locale has no prefix)
/hi                                 → home (Hindi)
/services                           → all categories
/services/[categorySlug]            → providers in a category
/providers/[providerId]             → public provider profile (approved only)
/login                              → phone number → OTP
/customer/…                         → customer area (requests, bookings, profile)
/provider/…                         → "Vishwakarma Kaushal Professional" (onboarding, jobs, profile)
/admin/…                            → "Vishwakarma Kaushal Admin" (verification queue, categories)
/privacy, /terms                    → legal pages
```

Each area has its **own layout and navigation**:

| Area | Route group | Layout | Who can access |
|---|---|---|---|
| Public | `(public)` | Site header + footer | Everyone |
| Auth | `(auth)` | Minimal, centred card | Signed-out users |
| Customer | `customer/` | Customer shell + bottom navigation on mobile | `customer` role |
| Provider | `provider/` | Professional shell + bottom navigation | `provider` role |
| Admin | `admin/` | Admin shell with side navigation; `noindex` | Any administration permission; roles and settings changes: Super Admin |

Admin lives inside the same app for now (per `CLAUDE.md`). Moving it to `admin.vishwakarmakaushal.com` later only needs a host rewrite in `proxy.ts`; the code stays where it is.

---

## 6. Folder structure

```text
frontend/web/
├── package.json                 # scripts: dev, build, lint, typecheck, test, test:e2e
├── .nvmrc
├── next.config.ts
├── proxy.ts                     # locale detection + optimistic auth redirect
├── messages/                # app-level shared translations (common, layout, errors, validation)
│   ├── en.json               # feature text lives in features/*/i18n/
│   └── hi.json
├── public/                      # static files: icons, og images, robots extras
├── e2e/                         # Playwright tests
│
├── app/
│   ├── [locale]/
│   │   ├── layout.tsx           # <html lang>, fonts, providers, NextIntlClientProvider
│   │   ├── (public)/
│   │   │   ├── layout.tsx       # SiteHeader + SiteFooter
│   │   │   ├── page.tsx         # homepage
│   │   │   ├── services/
│   │   │   └── providers/[providerId]/
│   │   ├── (auth)/login/
│   │   ├── customer/
│   │   ├── provider/
│   │   │   ├── layout.tsx       # requires provider role
│   │   │   └── onboarding/[step]/
│   │   ├── admin/
│   │   ├── not-found.tsx
│   │   └── error.tsx
│   ├── manifest.ts              # PWA manifest
│   ├── sitemap.ts
│   ├── robots.ts
│   └── globals.css              # Tailwind 4 + @theme design tokens
│
├── components/
│   ├── ui/                      # Button, Input, Card, Badge, Dialog … (shadcn-based)
│   ├── layout/                  # SiteHeader, MobileNavigation, SiteFooter, AreaShell
│   └── shared/                  # SectionHeading, EmptyState, LanguageSwitcher
│
├── features/                    # one folder per product capability; see web-feature-structure.md
│   ├── home/                    # hero, how it works, why us, provider CTA
│   ├── search/                  # search form + URL filter state
│   ├── services/                # service categories
│   ├── providers/               # provider cards, profiles, search results
│   ├── auth/                    # OTP login, current user
│   ├── onboarding/              # provider registration steps
│   └── admin-verification/      # review queue and decisions
│   # each: components/ hooks/ queries/ actions/ schemas/ types/ data/ lib/ config/ i18n/
│   #       + index.ts, server.ts, actions.ts (only the parts it needs)
│
├── services/
│   └── api/
│       ├── schema.d.ts          # generated from the backend OpenAPI document
│       ├── server-client.ts     # server-only typed client (sends the access token as Bearer)
│       ├── browser-client.ts    # typed client for Client Components (credentials: include)
│       ├── public-client.ts     # server client without cookies, for cached public data
│       └── errors.ts            # ProblemDetails → typed ApiError
│
├── hooks/                       # useMediaQuery, useDebouncedValue …
├── lib/                         # cn(), formatPaise(), formatDistance() …
├── config/
│   ├── env.ts                   # validated environment variables
│   └── site.ts                  # brand name, tagline, nav links
├── i18n/
│   ├── routing.ts               # locales: ["en", "hi"], defaultLocale: "en"
│   ├── navigation.ts            # locale-aware Link, redirect, useRouter
│   └── request.ts               # loads messages per request
└── types/                       # app-wide shared types
```

**Per-feature folders** are added only when needed. A feature with no API calls has no `queries/` folder. The full rules for what a feature folder contains are in [`web-feature-structure.md`](./web-feature-structure.md).

---

## 7. Layering and dependency rules

| From \ may import → | `app/` | `features/` | `components/` | `services/` | `lib/`, `hooks/`, `config/`, `types/`, `i18n/` |
|---|:-:|:-:|:-:|:-:|:-:|
| `app/` | ✅ | ✅ | ✅ | ⚠️ only via features | ✅ |
| `features/X` | ❌ | ✅ own feature; others only via their `index.ts` / `server.ts` / `actions.ts` (Client Components: `actions.ts` and `import type` only) | ✅ | ✅ | ✅ |
| `components/` | ❌ | ❌ | ✅ | ❌ | ✅ |
| `services/` | ❌ | ❌ | ❌ | ✅ | ✅ |

Why:
- **`components/` stays product-agnostic.** A `Button` knows nothing about providers, so it can be reused anywhere, including in the Expo app's design later.
- **Features don't reach into each other's internals.** If `admin-verification` needs a `ProviderStatusBadge`, `providers` exports it from `features/providers/index.ts`. This keeps changes local.
- **Only `services/api` talks to the backend.** API URL changes, cookie forwarding and error mapping live in one place.

These rules are enforced by ESLint (`eslint-plugin-boundaries` or the equivalent `no-restricted-imports` rules), so a wrong import fails `pnpm lint`.

---

## 8. Talking to the backend

### 8.1 Typed API clients

The backend publishes an OpenAPI document. The web app **generates TypeScript types** from it (`openapi-typescript`) and uses a small typed fetch client (`openapi-fetch`). If the backend changes a field, `pnpm typecheck` fails instead of the bug reaching users.

There are three thin clients over the same generated types:

| Client | Used by | Sends the user's access token? | Cacheable? |
|---|---|---|---|
| `getServerApi()` | Server Components and Server Actions that need the user | Yes, as `Authorization: Bearer` | Never in a shared cache |
| `publicApi` | Cached public reads (`"use cache"`) | No | Yes |
| `browserApi` | Client Components (TanStack Query, login, uploads) | Yes, the browser sends the cookie; refreshes once on `401` | Browser/TanStack only |

```ts
// services/api/server-client.ts: Server Components and Server Actions
import "server-only";
import createClient from "openapi-fetch";
import { cookies } from "next/headers";
import type { paths } from "./schema";
import { env } from "@/config/env";

export async function getServerApi() {
  const accessToken = (await cookies()).get(env.ACCESS_COOKIE_NAME)?.value;   // refreshed by proxy.ts if expired
  return createClient<paths>({
    baseUrl: env.API_BASE_URL,
    headers: {
      "X-VK-Client": "web",
      ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
    },
  });
}
```

```ts
// services/api/public-client.ts: cached public data, never user-specific
import "server-only";
import createClient from "openapi-fetch";
import type { paths } from "./schema";
import { env } from "@/config/env";

export const publicApi = createClient<paths>({ baseUrl: env.API_BASE_URL });
```

```ts
// services/api/browser-client.ts: Client Components (TanStack Query)
import createClient from "openapi-fetch";
import type { paths } from "./schema";

export const browserApi = createClient<paths>({
  baseUrl: process.env.NEXT_PUBLIC_API_BASE_URL,
  credentials: "include",                              // send the httpOnly token cookies
  headers: { "X-VK-Client": "web" },                   // required by the API's CSRF check
});
```

Regenerate the types with `pnpm api:types` whenever the backend contract changes.

### 8.2 Three ways data moves

| Need | Mechanism | Example |
|---|---|---|
| **Read data to render a page** | Server Component → `getServerApi()` | Provider profile page, provider dashboard |
| **Submit a form** | **Server Action** → `getServerApi()`, then revalidate or redirect | Save onboarding step, approve application |
| **Interactive client data** (live filters, polling, login) | **TanStack Query** / direct call → `browserApi` | Admin queue auto-refresh, search-as-you-type, OTP login |
| **Long lists** (infinite scroll) | Server Component renders page 1; `InfiniteList` (`components/shared/infinite-list.tsx`) calls a **Server Action** bound to the list's filters for page 2, 3, … when the user nears the end (IntersectionObserver, with a "Load more" button for keyboard users). The action returns the rendered items (the same `<XItems>` server component as page 1) and `hasMore`. The web sends no page size: the API's `PaginationPolicy` decides. Filters, search and sort stay in the URL (`search`, `sort`, `dir`; `lib/list-query.ts`) and go to the API, so every page is filtered and ordered on the server; the list gets a `key` from them so a new search starts at page 1. Admin lists, the customer's and professional's bookings, own feedback, public search results and the commission ledgers show search and a "Sort by" menu (a professional's public reviews: sort only, by leaving out `searchHint`; a list whose own order has a clear name passes it as `defaultLabel`, e.g. "Recommended") (`ListToolbar` / `SortSelect` in `components/shared`, choices per list in `lib/sort-options.ts`, matching the API's `ListSorts`) | Every admin list, bookings, notifications, feedback, search results |

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser
    participant N as Next.js server
    participant A as .NET API

    Note over B,A: Form submission via Server Action
    B->>N: Submit form (Server Action, cookie attached)
    N->>N: Validate with Zod
    N->>A: POST /api/v1/providers/me/submit<br/>(Authorization: Bearer access token)
    A-->>N: 204 No Content  or  ProblemDetails
    N->>N: Revalidate tag / redirect,<br/>or map errorCode → translated message
    N-->>B: Updated UI
```

### 8.3 Error mapping

The API returns Problem Details with a stable `errorCode` (e.g. `application.invalid_status`). `services/api/errors.ts` converts this into a typed `ApiError`. Components look the code up in the shared `errors` translation namespace (`errors.application.invalid_status`), so every backend error has an English and Hindi text, with a generic fallback for unknown codes.

---

## 9. Authentication and route protection

### 9.1 Tokens on the website

The website uses the same **JWT** model as the mobile app (decision 2026-12-05). Only the storage differs: the **API** puts both tokens into `httpOnly` cookies, so browser JavaScript never sees them.

| Cookie | Holds | Lifetime | Settings |
|---|---|---|---|
| `vk_at` | Access token (JWT) | 15 minutes | `httpOnly`, `Secure`, `SameSite=Lax`, `Domain=vishwakarmakaushal.com`, `Path=/` |
| `vk_rt` | Refresh token | 30 days, rotated on every use | `httpOnly`, `Secure`, `SameSite=Lax`, `Domain=vishwakarmakaushal.com`, `Path=/` |

- The login form calls the API directly (`POST /auth/otp/verify`); the API sets both cookies. Because the domain is `vishwakarmakaushal.com`, they reach both the website and the `api.` subdomain.
- **The browser** sends the cookies to the API automatically (`credentials: "include"`). If a call returns `401`, `browserApi` calls `POST /auth/refresh` **once** (shared across parallel calls) and retries.
- **The Next.js server** reads `vk_at` from the incoming request and sends it to the API as `Authorization: Bearer …`.
- **Expired access token on a page load:** `proxy.ts` decodes the expiry of `vk_at` (no verification needed; the API verifies). If it has expired and `vk_rt` exists, `proxy.ts` calls `POST /auth/refresh` server-to-server, sets the new cookies on the response, and passes the new token on to rendering. Server Components therefore always receive a valid token, and users aren't logged out every 15 minutes.
- If the refresh fails (expired, revoked, reused), both cookies are cleared and protected pages redirect to `/login`.
- Navigation uses `GET /api/v1/me` (user id, display name, roles, **permissions**, locale), fetched on the server during rendering. `getCurrentUser()` (in `features/auth`) wraps it in React's `cache()`, so a page makes **one** call per request. The UI uses permissions to decide what to show, for example the admin menu only for users with any admin permission.
- In local development, the web app and API run on `localhost` with different ports, which counts as the same site for cookies.

### 9.2 Protection in three layers

| Layer | What it does | Is it a security boundary? |
|---|---|---|
| `proxy.ts` | **Optimistic** check and token refresh: no tokens → redirect to `/login`. Fast, avoids flashing protected pages | ❌ No, only a convenience |
| Area `layout.tsx` / page | Reads the current user on the server; missing permission → redirect or 404 | ⚠️ Partly: protects rendering |
| **.NET API** | Validates the JWT and security stamp, checks the permission and record ownership on every request | ✅ **Yes, the real boundary** |

**Hiding a button is never security.** If the API would refuse the action, the UI should hide it; but the API must refuse it regardless.

Server Actions are public HTTP endpoints that can be called directly. They therefore never do privileged work themselves: they validate input and call the API with the user's access token, and the API checks the token, permission and ownership. No extra lookup is needed in the action.

---

## 10. State management

There is **no global client store** (Redux, Zustand) at the start. Each kind of state has a natural home:

| Kind of state | Where it lives | Example |
|---|---|---|
| **Server data** | Server Components (fetched on the server); TanStack Query for interactive client data | Categories, provider list, admin queue |
| **URL state** | Search params | Selected category, location, page number, filters |
| **Form state** | React Hook Form | Onboarding step fields |
| **Local UI state** | `useState` in the component | Mobile menu open, accordion expanded |
| **Current user** | API-issued JWT in `httpOnly` cookies; `/me` fetched on the server → small context for display only | Logged-in user's name and permissions |
| **Locale** | URL segment (`/hi/...`) via next-intl | Current language |

If a real need for shared client state appears later (e.g. a multi-page booking flow), add a small, scoped context first, and a library only if that becomes painful.

---

## 11. Forms and validation

**Stack:** React Hook Form + Zod 4 + `@hookform/resolvers`, submitting to Server Actions.

```mermaid
flowchart LR
    I[User input] --> C[Zod schema<br/>in browser<br/>instant feedback]
    C --> SA[Server Action<br/>same Zod schema<br/>re-validates]
    SA --> API[.NET API<br/>validates again +<br/>business rules]
```

- **One Zod schema per form**, in `features/<feature>/schemas/`. The same schema runs in the browser (fast feedback) and in the Server Action (cannot be bypassed).
- The API validates again and enforces business rules. **Client validation is for user experience, not security.**
- Validation messages are **translation keys**, not English text, so they appear in the user's language.
- Every field has a visible label, a hint where useful, and an error linked with `aria-describedby`. The first invalid field gets focus on submit.
- Phone inputs accept Indian formats (`98765 43210`, `+91…`) and normalise them before sending.

### Provider onboarding (multi-step)

```mermaid
flowchart LR
    S1[1. Basic profile] --> S2[2. Community details] --> S3[3. Identity documents] --> S4[4. Skills & services] --> S5[5. Experience & rates] --> R[Review & submit]
```

- Each step is its own route (`/provider/onboarding/[step]`), so the browser back button, refresh, and a dropped connection all behave predictably.
- Each step **saves a draft to the server** on "Save & continue". Providers can stop and resume later from any device.
- A progress indicator shows completed steps. The review page links back to each step.
- Which community evidence is required is **configuration from the API**, not hardcoded (the verification policy is not final).

---

## 12. File uploads

Identity and work-photo uploads follow the backend's presigned-URL design:

```mermaid
sequenceDiagram
    participant B as Browser (browserApi)
    participant A as .NET API
    participant S as S3

    B->>B: Pick file, check type/size, compress large photos
    B->>A: POST /providers/me/documents/upload-url (token cookie)
    A-->>B: presigned PUT URL + documentId
    B->>S: PUT file directly (with progress bar)
    B->>A: POST /providers/me/documents/{id}/confirm
    A-->>B: 204 No Content
```

The browser talks to the API directly here (no Server Action hop), because uploads are interactive, need progress feedback, and the browser already sends the token cookie.

- Photos are **resized and compressed in the browser** before upload, which saves mobile data.
- Upload progress, retry on failure, and a clear success state are shown.
- The camera can be used directly on phones (`accept="image/*" capture`).
- Document previews for admins use **short-lived URLs fetched on demand**. They are never placed in page HTML, logs or analytics.
- A consent checkbox ("My documents are used only for verification") is required before identity uploads.

---

## 13. Design system and components

### 13.1 Tokens

All visual values come from **Tailwind CSS 4 `@theme` variables** in `app/globals.css`. Components use token-based classes (`bg-primary`, `text-muted-foreground`), never raw hex values.

```css
@import "tailwindcss";

@theme {
  --color-navy-900: #172554;
  --color-navy-800: #1e3a8a;
  --color-accent: #f59e0b;
  --color-accent-hover: #d97706;
  --color-background: #f8fafc;
  --color-surface: #ffffff;
  --color-foreground: #0f172a;
  --color-muted-foreground: #64748b;
  --color-border: #e2e8f0;
  --color-success: #16a34a;
  --color-danger: #dc2626;

  --font-sans: var(--font-inter), var(--font-noto-devanagari), system-ui, sans-serif;
  --radius-card: 1rem;
}
```

Semantic aliases (`--color-primary`, `--color-ring` …) map onto these so shadcn/ui components pick up the brand automatically.

### 13.2 Component tiers

| Tier | Folder | Knows about the product? | Examples |
|---|---|---|---|
| **Primitives** | `components/ui/` | No | `Button`, `Input`, `Select`, `Card`, `Badge`, `Dialog`, `Sheet` |
| **Layout** | `components/layout/` | Only brand and navigation | `SiteHeader`, `MobileNavigation`, `SiteFooter`, `AreaShell` |
| **Shared** | `components/shared/` | Generic app patterns | `SectionHeading`, `EmptyState`, `LanguageSwitcher` |
| **Feature** | `features/*/components/` | Yes | `ServiceCategoryCard`, `ProviderCard`, `OnboardingStepper` |

### 13.3 Component patterns

- **Variants with `class-variance-authority` (cva)** instead of boolean props:

  ```tsx
  // ✅ <Button variant="accent" size="lg">   ❌ <Button isAccent isLarge>
  ```

- **Composition with `children`** for flexible layouts (`<Card><CardHeader/>…</Card>`).
- **`cn()` helper** (`clsx` + `tailwind-merge`) to merge classes safely.
- **shadcn/ui** components are copied into `components/ui/` and owned by us. Adapt them freely to the brand.
- Accessible by default: Radix-based primitives (via shadcn/ui) provide keyboard handling and focus management for dialogs, menus and selects.
- **Touch targets at least 44×44 px.** No essential action depends on hover.

---

## 14. Internationalization (English and Hindi)

**Library:** next-intl 4.

| Decision | Choice |
|---|---|
| Locales | `en` (default), `hi` |
| URL strategy | Default locale without prefix (`/services`), Hindi with prefix (`/hi/services`) |
| Detection | First visit: `Accept-Language` header; afterwards the user's choice, remembered in a cookie |
| Messages | Each feature keeps its own `i18n/en.json` + `hi.json` (namespace = feature name); shared text (`common`, `layout`, `errors`, `validation`) in app-level `messages/`; combined per locale in `i18n/messages.ts`. See [`web-feature-structure.md`](./web-feature-structure.md#9-translations-per-feature) |
| Server vs client | Server Components use `getTranslations()`; Client Components get only the namespaces they need via `NextIntlClientProvider` |
| Fonts | Inter (Latin) + Noto Sans Devanagari (Hindi) via `next/font`, both in the `--font-sans` stack |
| Numbers and money | `Intl.NumberFormat("en-IN")` / `"hi-IN"` → ₹1,25,000 (Indian digit grouping) |
| Dates | `Intl.DateTimeFormat` with the active locale, `Asia/Kolkata` time zone |
| SEO | `hreflang` alternates for every public page; `<html lang>` set per locale |

Rules:
- **No hardcoded user-facing strings** in components. Text goes in message files.
- Brand names stay consistent: "Vishwakarma Kaushal" / "विश्वकर्मा कौशल".
- Hindi text is usually longer than English, so layouts must not assume fixed text widths. Test both languages at 320 px.
- Unreviewed Hindi falls back to English and is tracked. Machine translation is never shipped as final.

---

## 15. Error, loading and empty states

Every data-driven screen handles all four states:

| State | Implementation |
|---|---|
| **Loading** | `loading.tsx` or `<Suspense fallback={<Skeleton/>}>` with skeletons the same size as the final content (no layout shift) |
| **Empty** | `EmptyState` component with an explanation and a next action ("No carpenters near you yet. Try a wider area.") |
| **Error** | Route-level `error.tsx` with a retry button; API errors mapped to translated messages; `global-error.tsx` as a last resort |
| **Success** | Clear confirmation (toast or inline message), and focus moved to the confirmation for screen readers |

Queries that a page depends on use `readOrThrow` (`services/api/unavailable.ts`): null means the API said there is nothing; a failing API throws and the area's `error.tsx` offers "Try again". Pages that need the user call `requireSession()`, so nobody is sent to sign-in because the API is down; `getCurrentUser()` is for parts that can do without.

`not-found.tsx` handles unknown routes and records the user isn't allowed to see. Technical details (stack traces, raw API errors) are never shown to users.

---

## 16. Demo data

The site shows no demo content (decision 2026-12-30). The home page's professionals are real: approved, bookable, best rated first (`GET /api/v1/providers/featured`), and the section is hidden while there are none.

If demo content is ever needed again, label it clearly, keep it out of `services/api`, and never show it as verified.

---

## 17. Performance

### Targets (measured on a mid-range Android phone over 4G)

| Metric | Target |
|---|---|
| Largest Contentful Paint (LCP) | < 2.5 s |
| Interaction to Next Paint (INP) | < 200 ms |
| Cumulative Layout Shift (CLS) | < 0.1 |
| JavaScript for the homepage | as small as possible; review any Client Component that adds noticeable weight |

### Techniques

- Server Components and streaming by default; Client Components only at interactive leaves.
- **No request waterfalls:** independent data on a page is fetched in parallel (`Promise.all`, or separate `<Suspense>` boundaries that each fetch their own data), never one `await` after another.
- **Deduplicate per request:** shared reads such as the current user are wrapped in React `cache()`.
- `next/image` with explicit sizes, modern formats and lazy loading below the fold. The hero image is prioritised.
- `next/font` self-hosts fonts with `display: swap` and subsetting. Noto Sans Devanagari is declared with its Unicode range, so English pages only download it if Devanagari text (such as the Hindi brand name) actually appears.
- Cache public data with Cache Components; partial prefetching for links.
- Avoid heavy libraries (date, chart, animation) on public pages. Load rarely used ones dynamically.
- **Bundle budget:** the build output is checked on every pull request; a page whose client JavaScript grows noticeably needs a reason.
- Respect `prefers-reduced-motion`; keep animations short and optional.
- Consider enabling the React Compiler once confirmed stable with the installed versions, to remove most manual memoisation.

### Scaling the web tier

- The Next.js server is **stateless**: no server-side sessions, no files on local disk. Any number of instances can run behind a load balancer.
- Static assets (`/_next/static`, images, fonts) are served from a CDN with long cache lifetimes.
- With more than one instance, the Cache Components cache needs a **shared cache handler** (see [section 4](#4-rendering-strategy)).
- Public pages are cached, so most traffic never reaches the .NET API.
- **No jumping while loading** (layout shift below 0.1): the public `<main>` is at least one screen high, so the footer is never shown first and then pushed down. The announcement banner is part of the ready-made HTML (`SiteAnnouncementFallback`).
- **Forms load on their own page:** a form with Zod or React Hook Form that a feature exports next to widely used components is exported through `next/dynamic` (see `login-form-lazy.tsx`), otherwise every page downloads it.
- **Touch screens** (`pointer: coarse`): controls answer to about 44px. Small buttons and filter chips grow; a text link on its own line gets the `tap-area` utility (`globals.css`). Fields use 16px text, or iPhones zoom in.
- Check changes at 320, 360, 412 and 768px in English and Hindi. Results of the last check: `docs/testing/speed-and-mobile-findings.md`.

---

## 18. SEO and PWA

### SEO

- `generateMetadata` on every public page: title, description, Open Graph and Twitter images, canonical URL, `hreflang` alternates.
- `app/sitemap.ts` lists the public pages in both languages (not professionals' pages: the API has no public list of them); `app/robots.ts` blocks `/customer`, `/provider`, `/admin`, `/api`.
- Structured data (JSON-LD) for the organisation and service categories. Provider-level structured data only for **real, approved** providers, never demo data.
- Semantic headings (one `h1` per page) and descriptive link text.

### PWA (installable web app)

- `app/manifest.ts` with app name, icons, theme colour (navy) and `display: "standalone"`, so users can "Add to Home screen".
- Offline support is **not** in scope initially. A simple offline fallback page can be added later with a service worker.
- Push notifications on the web are a later decision; the mobile app will use FCM.

---

## 19. Security

| Risk | Control |
|---|---|
| Token theft via XSS | Access and refresh tokens only in `httpOnly` cookies set by the API; nothing auth-related in `localStorage` or client JS |
| XSS | React escapes output by default; no `dangerouslySetInnerHTML` with user content; **Content Security Policy** with nonces set in `proxy.ts` |
| CSRF | `SameSite=Lax` cookies; the API rejects state-changing requests without the `X-VK-Client` header (forces a CORS preflight) and allows credentials only from the web origins; Next.js checks `Origin` for Server Actions |
| Server Actions called directly | Every action validates input (Zod) and does nothing privileged itself; the API checks token, permission and ownership |
| Tokens leaking from the server | `getServerApi()` sends only the access token, never the refresh token or other cookies; tokens are never logged |
| Secrets in the browser bundle | Only `NEXT_PUBLIC_*` variables reach the browser, and they contain nothing secret; server code uses `import "server-only"` |
| Leaking private documents | Presigned URLs fetched on demand, short expiry, never cached, never logged |
| Clickjacking and sniffing | Security headers: `X-Frame-Options: DENY` / CSP `frame-ancestors 'none'`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, HSTS |
| Admin pages indexed | `noindex` metadata and `robots.ts` exclusions; access checked on server and API |
| Personal data in analytics | No phone numbers, names or document data sent to analytics or error-tracking tools |

---

## 20. Testing strategy

| Test type | Tool | What it covers |
|---|---|---|
| **Unit** | Vitest | Helpers (`formatPaise`, phone normalisation), Zod schemas, error mapping |
| **Component** | Vitest + Testing Library | Components render the right states, are accessible by role/label, and respond to user events |
| **End-to-end** | Playwright | Key journeys: browse categories, switch language, login, onboarding steps, admin approve/reject (against a mocked or test API) |
| **Responsive** | Playwright projects | Same tests at 320 px (smallest supported), 390 px (common phone), 768 px (tablet), 1280 px (laptop), 1536 px (desktop) |
| **Accessibility** | `@axe-core/playwright` | Automated checks on every public page and main form; manual keyboard and screen reader checks for new flows |
| **Static checks** | TypeScript, ESLint | Strict types, import boundaries, React and Next.js rules |
| **Translations** | `pnpm i18n:check` | Every `en.json` has a `hi.json` with the same keys |

**Built so far (2026-12-31):** the end-to-end main journey, `e2e/main-journey.spec.ts`: a professional registers, the admin approves, a new customer books, the work is finished, paid and rated, at 390 px and 1280 px. Run `pnpm test:e2e` from `frontend/web/`; it needs local PostgreSQL and Chrome, and starts its own API (port 5293), site (port 3100, built into `.next-e2e`) and database (`vishwakarma_kaushal_e2e`, override with `VK_E2E_DATABASE`), so development copies are not touched. Vitest, the accessibility checks, the other sizes and `i18n:check` are not set up yet.

**Quality gates:** lint, typecheck, unit/component tests, `i18n:check` and a production build run on every pull request once CI exists. End-to-end tests run before each release.

Test principles:
- Query elements the way users find them: `getByRole("button", { name: … })`, not CSS selectors.
- Test both English and Hindi for key pages (layout overflow, fonts).
- An automated accessibility pass is necessary but not enough. Don't claim compliance without manual checks.

---

## 21. Configuration and environments

- All environment variables are declared and validated in `config/env.ts` (public; checked by hand, because it is part of every page and Zod would add about 33 KB) and `config/server-env.ts` (server only, with Zod). The app fails at startup if one is missing or malformed.
- `.env.example` lists every variable with placeholder values. Real values live in `.env.local` (git-ignored) or the hosting platform.

| Variable | Exposed to browser? | Purpose |
|---|---|---|
| `API_BASE_URL` | No | .NET API address used by the Next.js server (may be an internal address) |
| `NEXT_PUBLIC_API_BASE_URL` | Yes | Public .NET API address used by the browser |
| `ACCESS_COOKIE_NAME` / `REFRESH_COOKIE_NAME` | No | Names of the API's token cookies (`vk_at`, `vk_rt`), used by `getServerApi()` and `proxy.ts` |
| `NEXT_PUBLIC_SITE_URL` | Yes | Canonical URLs, Open Graph, sitemap |

| Environment | Notes |
|---|---|
| Development | `pnpm dev`; API on localhost or a mock; demo content on |
| Staging | Real API in test mode; fake data only; `noindex` everywhere |
| Production | `vishwakarmakaushal.com`; hosting platform not yet decided |

---

## 22. Coding conventions

| Topic | Convention |
|---|---|
| File names | `kebab-case.tsx` (`provider-card.tsx`); Next.js special files as required (`page.tsx`, `layout.tsx`) |
| Component names | `PascalCase` (`ProviderCard`) |
| Exports | Named exports; default exports only where Next.js requires them (pages, layouts) |
| Props | `type ProviderCardProps = { … }` next to the component; no `any`; `unknown` + narrowing when needed |
| Imports | `@/` alias from the `frontend/web/` root; no deep relative paths like `../../../` |
| Server-only code | Starts with `import "server-only"` |
| Client components | `"use client"` at the top, kept small, named for their behaviour (`mobile-menu-toggle.tsx`) |
| Async route props | `params` and `searchParams` are async in Next.js 16 and must be awaited |
| Styling | Tailwind utility classes with tokens; variants via cva; no inline style objects except for dynamic values |
| Formatting | Prettier with the Tailwind plugin (class sorting); ESLint must pass with no warnings |
| Commits | Conventional Commits |

---

## 23. Open decisions

| Decision | Notes |
|---|---|
| Hosting platform (Vercel, AWS Amplify, containers on AWS) | Affects caching, image optimisation and CSP setup |
| Analytics and error tracking tools | Must respect the "no personal data" rule |
| Web push notifications | Mobile app will use FCM; web push is optional |
| Offline support / service worker | Not in the first milestones |
| Admin on a subdomain | Possible later via `proxy.ts` host rewrite |
| React Compiler | Enable once confirmed stable with the installed versions |
| Brand assets (logo, illustrations, photography) | Placeholder wordmark until a logo exists |
| Third language (e.g. Marathi, Gujarati) | next-intl supports adding locales without restructuring |

When a decision is made, record it as an ADR in `docs/architecture/decisions/` and update this document.

---

## 24. Standards this design follows

| Area | Standard / reference |
|---|---|
| Framework practice | Next.js App Router guidance: Server Components by default, Server Actions, Cache Components, `proxy.ts` |
| Accessibility | WCAG 2.2 level AA as the target |
| Performance | Google Core Web Vitals (LCP, INP, CLS) |
| Security | OWASP Top 10 and OWASP ASVS (session management, XSS, CSRF); CSP Level 3 |
| Cookies | `httpOnly`, `Secure`, `SameSite` per RFC 6265bis |
| Internationalisation | Unicode CLDR via the `Intl` APIs; `hreflang` for multilingual SEO |
| API contract | OpenAPI-generated types shared with the backend |
| Data protection | India's DPDP Act 2023; UIDAI guidance on Aadhaar (see `database-design.md` §14.1) |
