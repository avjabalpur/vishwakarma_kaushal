# Web Feature Structure

**Status:** Draft for discussion  
**Last updated:** 2026-12-05  
**Applies to:** `frontend/web/`

This document explains **how we organise the web app by feature**: what a feature is, what a feature folder contains, what each file type is for, how features talk to each other, and how to add a new one. It expands section 6–7 of [`web-architecture.md`](./web-architecture.md).

---

## Contents

1. [What "feature-based" means](#1-what-feature-based-means)
2. [Where code lives: the four homes](#2-where-code-lives-the-four-homes)
3. [Anatomy of a feature folder](#3-anatomy-of-a-feature-folder)
4. [Each subfolder in detail](#4-each-subfolder-in-detail)
5. [The public API of a feature](#5-the-public-api-of-a-feature)
6. [Server and client code inside a feature](#6-server-and-client-code-inside-a-feature)
7. [How pages use features](#7-how-pages-use-features)
8. [How features use each other](#8-how-features-use-each-other)
9. [Translations per feature](#9-translations-per-feature)
10. [Tests per feature](#10-tests-per-feature)
11. [Feature catalogue for Vishwakarma Kaushal](#11-feature-catalogue-for-vishwakarma-kaushal)
12. [Worked examples](#12-worked-examples)
13. ["Where does this code go?" decision guide](#13-where-does-this-code-go-decision-guide)
14. [Adding a new feature: checklist](#14-adding-a-new-feature-checklist)
15. [Naming conventions](#15-naming-conventions)
16. [Rules enforced by tooling](#16-rules-enforced-by-tooling)

---

## 1. What "feature-based" means

There are two common ways to organise a frontend:

| By file type (what we **don't** do) | By feature (what we **do**) |
|---|---|
| `components/` with 200 files from every area | `features/onboarding/components/` with only onboarding's components |
| `hooks/`, `types/`, `utils/` all mixed together | Each feature keeps its own hooks, types and helpers |
| Changing "provider onboarding" touches 8 folders across the app | Changing onboarding happens almost entirely inside `features/onboarding/` |
| Hard to delete or rewrite an area | Delete the folder, fix the few imports that break |

**A feature is a product capability a user would recognise**, such as "provider onboarding", "service categories", or "admin verification". It is not a technical layer ("forms", "api") and not a single screen.

A feature usually:
- maps to one **backend module** (see [section 11](#11-feature-catalogue-for-vishwakarma-kaushal)),
- appears on **one or more pages**,
- has its own **components, data, validation and translations**.

---

## 2. Where code lives: the four homes

Every file in `frontend/web/` belongs to exactly one of these homes:

```mermaid
flowchart TB
    APP["<b>app/</b> (routes)<br/>Which URL shows what.<br/>Thin pages and layouts."]
    FEAT["<b>features/&lt;name&gt;/</b><br/>Everything specific to one<br/>product capability."]
    SHARED["<b>components/ · hooks/ · lib/</b><br/>Generic building blocks with<br/>no product knowledge."]
    PLATFORM["<b>services/api/ · config/ · i18n/ · types/</b><br/>App-wide plumbing:<br/>API clients, env, locales."]

    APP --> FEAT
    APP --> SHARED
    FEAT --> SHARED
    FEAT --> PLATFORM
    SHARED --> PLATFORM
```

| Home | Contains | Knows about the product? |
|---|---|---|
| `app/` | `page.tsx`, `layout.tsx`, `loading.tsx`, `error.tsx`, metadata | Only which features to show |
| `features/<name>/` | Components, hooks, queries, actions, schemas, types, data, lib, config and translations for one capability | **Yes** |
| `components/`, `hooks/`, `lib/` | `Button`, `Card`, `SiteHeader`, `useMediaQuery`, `cn()`, `formatPaise()` | No (brand and layout only) |
| `services/api/`, `config/`, `i18n/`, `types/` | Typed API clients, env validation, locale routing, app-wide types | No |

**Arrows only point downward.** A `Button` never imports from a feature. A feature never imports from `app/`.

---

## 3. Anatomy of a feature folder

This is the **full menu**. A feature creates only the folders it actually needs. Most features use 3–5 of them.

```text
features/<feature-name>/
├── components/        # React components for this feature (server and client)
├── hooks/             # client-side hooks for this feature
├── queries/           # server-only functions that READ data from the API
├── actions/           # Server Actions that CHANGE data ("use server")
├── schemas/           # Zod schemas: form validation and response parsing
├── types/             # TypeScript types for this feature's domain
├── data/              # static content and clearly labelled demo data
├── lib/               # pure helper functions used only by this feature
├── config/            # feature configuration: constants, routes, query keys, limits
├── i18n/              # this feature's translations: en.json, hi.json
├── index.ts           # PUBLIC API: components, types, schemas, config
├── server.ts          # PUBLIC API: server-only queries
└── actions.ts         # PUBLIC API: Server Actions other code may call
```

`i18n/` is expected in **every feature that shows text**. The other folders are created when the feature needs them.

| Folder / file | Holds | Runs where | Typical example |
|---|---|---|---|
| `components/` | UI pieces of the feature | Server by default, client when marked | `provider-card.tsx`, `onboarding-stepper.tsx` |
| `hooks/` | Reusable client logic | Browser | `use-onboarding-progress.ts` |
| `queries/` | Data reads from the API | Server only | `get-provider-profile.ts` |
| `actions/` | Form submissions / mutations | Server only (called from browser) | `submit-application.ts` |
| `schemas/` | Zod validation | Both | `basic-profile-schema.ts` |
| `types/` | Feature types | Both (types only) | `provider-summary.ts` |
| `data/` | Static lists, demo records | Both | `demo-providers.ts`, `how-it-works-steps.ts` |
| `lib/` | Pure functions | Both | `calculate-completion.ts` |
| `config/` | Fixed values and settings for the feature | Both | `config/steps.ts`, `config/query-keys.ts`, `config/routes.ts` |
| `i18n/` | Translations for the feature's text | Loaded on the server, passed to the client as needed | `i18n/en.json`, `i18n/hi.json` |
| `index.ts` | Components, types, schemas, config other code may use | Both | `export { ProviderCard } from "./components/provider-card"` |
| `server.ts` | Queries other code may use | Server only | `export { getProviderProfile } from "./queries/get-provider-profile"` |
| `actions.ts` | Server Actions other code may call | Server (callable from browser) | `export { approveProvider } from "./actions/approve-provider"` |

---

## 4. Each subfolder in detail

### 4.1 `components/`

The feature's UI. Components follow `CLAUDE.md` section 8 (small, focused, composable).

- **Server Components by default.** Add `"use client"` only to the small interactive pieces.
- Build on `components/ui` primitives. A feature component **composes** `Card`, `Badge` and `Button`; it does not restyle them from scratch.
- Larger features may group components by sub-area: `components/steps/`, `components/review/`.
- Props are explicit types next to the component. No `any`.
- All visible text comes from translations (`useTranslations` / `getTranslations`).

```tsx
// features/providers/components/provider-card.tsx  (Server Component)
import { getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { DemoBadge } from "@/components/shared/demo-badge";
import type { ProviderSummary } from "../types/provider-summary";

type ProviderCardProps = { provider: ProviderSummary };

export async function ProviderCard({ provider }: ProviderCardProps) {
  const t = await getTranslations("providers.card");
  return (
    <Card>
      <h3>{provider.displayName}</h3>
      <p>{t("experience", { years: provider.experienceYears })}</p>
      {provider.isDemo ? <DemoBadge /> : provider.isVerified && <Badge variant="success">{t("verified")}</Badge>}
    </Card>
  );
}
```

### 4.2 `hooks/`

Client-side logic reused by several components in the feature: TanStack Query hooks, form helpers, UI state.

- Hooks are used only by Client Components (hooks can't run in Server Components). Hook files don't need a `"use client"` directive; the directive belongs on the component that marks the client boundary.
- If a hook is useful to many features and has no product knowledge, it belongs in the shared `hooks/` instead.

```ts
// features/admin-verification/hooks/use-pending-applications.ts
import { useQuery } from "@tanstack/react-query";
import { browserApi } from "@/services/api/browser-client";
import { QUERY_KEYS } from "../config/query-keys";

export function usePendingApplications(page: number) {
  return useQuery({
    queryKey: [...QUERY_KEYS.pending, page],
    queryFn: () => browserApi.GET("/admin/applications", { params: { query: { status: "submitted", page } } }),
    refetchInterval: 60_000,
  });
}
```

### 4.3 `queries/` (server-only reads)

Functions that **read** data from the API for Server Components. One function per file, named `get…`.

- Start with `import "server-only"`.
- Call the API through `services/api` clients only, never `fetch` to the API directly.
- Public, cacheable data uses `publicApi` with `"use cache"`. User-specific data uses `getServerApi()` and is never cached across users.
- Return **feature types**, not raw API shapes, when the UI needs a different shape. Map inside the query.

```ts
// features/services/queries/get-service-categories.ts
import "server-only";
import { cacheLife, cacheTag } from "next/cache";
import { publicApi } from "@/services/api/public-client";
import type { Locale } from "@/i18n/routing";
import type { ServiceCategory } from "../types/service-category";

export async function getServiceCategories(locale: Locale): Promise<ServiceCategory[]> {
  "use cache";
  cacheLife("hours");
  cacheTag("service-categories");
  const { data } = await publicApi.GET("/service-categories");
  return (data ?? []).map((c) => ({ slug: c.slug, name: locale === "hi" ? c.nameHi : c.nameEn, icon: c.icon }));
}
```

### 4.4 `actions/` (Server Actions)

Functions that **change** data. One action per file, named with a verb (`saveBasicProfile`, `approveProvider`).

Every action follows the same four steps:

1. **Validate** the input with the feature's Zod schema (never trust the browser).
2. **Call the API** through `getServerApi()`, which sends the user's access token. The API checks the token, permission and ownership, so the action needs no separate check.
3. **Refresh affected data**: `updateTag` for data the user should see changed immediately (read-your-own-writes), `revalidateTag` for shared public data, or `redirect`. Check the exact signatures in the bundled Next.js 16 docs.
4. **Return a typed result**: `{ ok: true }` or `{ ok: false, errorCode, fieldErrors? }`. Never throw raw API errors to the UI.

```ts
// features/onboarding/actions/save-basic-profile.ts
"use server";
import { z } from "zod";
import { getServerApi } from "@/services/api/server-client";
import { toActionResult, type ActionResult } from "@/services/api/errors";
import { basicProfileSchema } from "../schemas/basic-profile-schema";

export async function saveBasicProfile(input: unknown): Promise<ActionResult> {
  const parsed = basicProfileSchema.safeParse(input);
  if (!parsed.success) {
    return { ok: false, errorCode: "validation", fieldErrors: z.flattenError(parsed.error).fieldErrors };
  }

  const api = await getServerApi();
  const response = await api.PUT("/providers/me", { body: parsed.data });
  return toActionResult(response);
}
```

A Server Action is a public HTTP endpoint. It must never do privileged work itself; it only validates input and calls the API, which is the real security boundary.

### 4.5 `schemas/`

Zod schemas. Used by **both** the form in the browser (instant feedback) and the Server Action (security).

- One schema per form or step: `basic-profile-schema.ts`, `services-step-schema.ts`.
- Error messages are **translation keys** (`"validation.required"`), not English text.
- Derive form types from schemas: `type BasicProfileInput = z.infer<typeof basicProfileSchema>`.
- When the mobile app starts, these are the first candidates to move into `frontend/packages/`.

### 4.6 `types/`

TypeScript types describing the feature's data as the **UI** sees it (`ProviderSummary`, `OnboardingStep`).

- Raw API types come from the generated `services/api/schema.d.ts`. Don't hand-copy them here.
- Define a feature type only when the UI shape differs from the API shape or no API exists yet (demo phase).
- Types only. No runtime code.

### 4.7 `data/`

Two kinds of static data, always in **separate files**:

| Kind | File name | Example | Rule |
|---|---|---|---|
| **Static content** | descriptive name | `how-it-works-steps.ts` (icon + translation key per step) | Real product content; text through translation keys |
| **Demo data** | `demo-*.ts` | `demo-providers.ts` | Every record has `isDemo: true`; never imported by `services/api`; a query may return it only while the API doesn't exist yet and only when `NEXT_PUBLIC_SHOW_DEMO_CONTENT` is on |

### 4.8 `lib/`

Small **pure functions** (no React, no API calls) used inside this feature: `calculate-completion.ts`, `format-price-range.ts`. Easy to unit test. If a helper becomes useful across features, move it to the shared `lib/`.

### 4.9 `config/`

Fixed values and settings that belong to this feature, one concern per file:

| File | Holds | Example |
|---|---|---|
| `config/steps.ts` | Ordered steps or sections | `ONBOARDING_STEPS` |
| `config/limits.ts` | Sizes and counts | `MAX_WORK_PHOTOS`, `MAX_DOCUMENT_SIZE_MB` |
| `config/query-keys.ts` | TanStack Query keys | `QUERY_KEYS.pending` |
| `config/routes.ts` | The feature's URLs, built in one place | `onboardingStepPath("documents")` |
| `config/cache-tags.ts` | Cache tags the feature reads or revalidates | `providerTag(id)` |

```ts
// features/onboarding/config/steps.ts
export const ONBOARDING_STEPS = ["basic-profile", "community", "documents", "services", "experience"] as const;
export type OnboardingStepId = (typeof ONBOARDING_STEPS)[number];
```

```ts
// features/onboarding/config/limits.ts
export const MAX_WORK_PHOTOS = 10;
export const MAX_DOCUMENT_SIZE_MB = 5;
```

Rules:
- **Static values only.** No API calls, no React.
- App-wide settings (environment variables, site name, locales) stay in the shared `config/` folder at the app root. A feature's `config/` holds only what belongs to that feature.
- **Business rules that are not decided yet** (required verification evidence, pricing, commission) do **not** go here. They come from the API or app configuration (`CLAUDE.md` section 9).

### 4.10 `i18n/`

The feature's own translations, one JSON file per language:

```text
features/onboarding/i18n/
├── en.json
└── hi.json
```

```json
// features/onboarding/i18n/en.json
{
  "steps": { "basicProfile": "Basic profile", "community": "Community details" },
  "actions": { "saveAndContinue": "Save & continue" },
  "validation": { "phoneInvalid": "Enter a valid 10-digit mobile number" }
}
```

- Keys are **relative to the feature**. The app loads the file under the feature's namespace, so components call `useTranslations("onboarding")` and use `t("steps.basicProfile")`.
- `en.json` and `hi.json` must have the **same keys**. A check script (`pnpm i18n:check`) fails if one file is missing a key.
- Until a Hindi translation is reviewed, `hi.json` keeps the English text for that key and the key is listed for review. Machine translation is never shipped as final.
- How the files are combined is described in [section 9](#9-translations-per-feature).

---

## 5. The public API of a feature

Other code may import from a feature **only** through its entry files:

| Entry file | Contains | Imported by |
|---|---|---|
| `index.ts` | Components (Server and Client), types, schemas, config | `app/` pages and layouts, other features' **Server** Components |
| `server.ts` | Queries (server-only reads) | `app/` pages and layouts, other features' queries |
| `actions.ts` | Server Actions | Anything, including Client Components (Next.js turns an action import into a safe reference) |

```ts
// features/providers/index.ts
export { ProviderCard } from "./components/provider-card";
export { ProviderStatusBadge } from "./components/provider-status-badge";
export type { ProviderSummary } from "./types/provider-summary";
```

```ts
// features/providers/server.ts
import "server-only";
export { getProviderProfile } from "./queries/get-provider-profile";
export { searchProviders } from "./queries/search-providers";
```

```ts
// features/admin-verification/actions.ts
export { approveProvider } from "./actions/approve-provider";
export { rejectProvider } from "./actions/reject-provider";
```

**Why three entry files?** Each one has a different "where can this run" rule:
- Queries are server-only. If they were exported from `index.ts`, any Client Component importing that barrel would pull them into the browser graph, and the `server-only` guard would fail the build.
- Server Actions must be importable from Client Components (that is how forms call them), so they can't sit behind the `server-only` guard in `server.ts`.
- Everything else is UI and definitions, in `index.ts`.

**Client Components never import a feature barrel** (`index.ts`), not even their own. A barrel re-exports Server Components too, and pulling them into the browser graph either fails the build or bloats the bundle. Client Components import with relative paths inside their feature; `import type` from any barrel is fine because types disappear at build time. If a Client Component needs UI from another feature, a Server Component passes it in as `children` or props.

**Why have entry files at all?** They make a feature's internals private. `onboarding` can rename or reorganise its files freely, as long as its entry files keep the same exports.

Inside a feature, files import each other with **relative paths** (`../schemas/basic-profile-schema`), never through the feature's own entry files. This avoids circular imports.

---

## 6. Server and client code inside a feature

| File kind | Marker | Can use | Cannot use |
|---|---|---|---|
| Server Component | *(none, default)* | `await`, queries, `getTranslations` | `useState`, `onClick`, browser APIs |
| Client Component | `"use client"` at top | state, effects, events, `useTranslations`, client hooks, Server Actions, `browserApi` | queries, feature barrels (`index.ts`), `server-only` code, secrets |
| Query | `import "server-only"` | `getServerApi`, `publicApi`, `"use cache"` | browser APIs |
| Server Action | `"use server"` at top | `getServerApi`, `updateTag` / `revalidateTag`, `redirect` | browser APIs |
| Hook | *(none)* | React hooks, `browserApi` | server-only code |
| Schema / type / lib / config | *(none)* | pure code | React hooks, API calls |

**Keep Client Components at the leaves.** A typical feature screen looks like this:

```text
OnboardingStepPage (Server, in app/)            ← fetches the draft via a query
└── OnboardingLayout (Server, feature)
    ├── OnboardingStepper (Server)               ← shows progress
    └── BasicProfileForm ("use client")          ← React Hook Form, calls saveBasicProfile action
        └── PhotoUploadField ("use client")
```

---

## 7. How pages use features

Pages in `app/` are **thin**: they read route parameters, fetch data through feature queries, and arrange feature components. No business logic, no direct API calls, no large JSX.

```tsx
// app/[locale]/(public)/page.tsx: the homepage
import { setRequestLocale } from "next-intl/server";
import { HeroSection, HowItWorks, WhyVishwakarmaKaushal, ProviderCta } from "@/features/home";
import { CategoryGrid } from "@/features/services";
import { getServiceCategories } from "@/features/services/server";
import { FeaturedProviders } from "@/features/providers";

export default async function HomePage({ params }: PageProps<"/[locale]">) {
  const { locale } = await params;
  setRequestLocale(locale);
  const categories = await getServiceCategories(locale);

  return (
    <>
      <HeroSection categories={categories} />
      <CategoryGrid categories={categories} />
      <HowItWorks />
      <WhyVishwakarmaKaushal />
      <FeaturedProviders />
      <ProviderCta />
    </>
  );
}
```

A page that grows beyond composing ~5–8 feature components is a sign that a feature component is missing.

---

## 8. How features use each other

| Situation | What to do |
|---|---|
| Feature A shows a small piece owned by feature B (e.g. admin review shows a `ProviderStatusBadge`) | Import it from B's `index.ts`. B exports it on purpose |
| Two features need the same **generic** UI (e.g. an image gallery) | Move it to `components/shared/` |
| Two features need the same **product** concept (e.g. both need provider types) | The feature that **owns** the concept exports it; the other imports it |
| Feature A needs B's internals | Don't. Ask B to export what's needed, or rethink the boundary |
| Features import each other in a circle (A → B → A) | Not allowed. Move the shared part down into the owner or `components/shared/` |

**Ownership rule:** every product concept has one owning feature. `providers` owns provider types and cards; `services` owns categories; `onboarding` owns the registration flow. Other features borrow; they don't copy.

---

## 9. Translations per feature

Translations live **with the feature** that owns the text, plus a small shared set at the app level:

| Location | Namespace | Holds |
|---|---|---|
| `features/<name>/i18n/{en,hi}.json` | the feature name (`home`, `onboarding`, `adminVerification`) | All text for that feature |
| `messages/{en,hi}.json` (app root) | `common`, `layout`, `errors`, `validation` | Shared words ("Save", "Continue"), header/footer text, API error codes, generic validation messages |

### How the files are combined

A single registry in the app-level `i18n/` folder imports every feature's file and places it under its namespace. next-intl then sees one combined message object per language:

```ts
// i18n/messages.ts
import type { Locale } from "./routing";

// One list for all languages: namespace → folder under features/
const FEATURE_NAMESPACES = {
  home: "home",
  services: "services",
  providers: "providers",
  onboarding: "onboarding",
  adminVerification: "admin-verification",
} as const;

export async function loadMessages(locale: Locale) {
  const [shared, ...features] = await Promise.all([
    import(`@/messages/${locale}.json`),                       // common, layout, errors, validation
    ...Object.values(FEATURE_NAMESPACES).map((folder) => import(`@/features/${folder}/i18n/${locale}.json`)),
  ]);
  const namespaces = Object.keys(FEATURE_NAMESPACES);
  return {
    ...shared.default,
    ...Object.fromEntries(features.map((m, i) => [namespaces[i], m.default])),
  };
}
```

```ts
// i18n/request.ts
import { getRequestConfig } from "next-intl/server";
import { hasLocale } from "next-intl";
import { loadMessages } from "./messages";
import { routing } from "./routing";

export default getRequestConfig(async ({ requestLocale }) => {
  const requested = await requestLocale;
  const locale = hasLocale(routing.locales, requested) ? requested : routing.defaultLocale;
  return { locale, messages: await loadMessages(locale) };
});
```

The registry is explicit on purpose: adding a feature means adding **one line**, for every language at once, which is easy to review. The files load in parallel, and only on the server. TypeScript types for message keys are generated from the English files, so a typo in `t("…")` fails `pnpm typecheck`. If the bundler can't resolve the template imports with the installed version, fall back to one explicit `import()` per namespace and locale.

### Rules

- Feature components use **their own namespace** (`useTranslations("onboarding")`), plus `common` for shared words. They never read another feature's namespace; if they need its text, they use its exported component instead.
- Shared components (`components/`) use `common` / `layout`, or take text as props.
- API error codes (`provider.not_found`) are translated in the app-level `errors` namespace, because any feature can receive them.
- Client Components receive only the namespaces they need through `NextIntlClientProvider`, to keep the browser payload small.
- `pnpm i18n:check` verifies that every `en.json` has a matching `hi.json` with the same keys, across all features and the app-level files.
- Removing a feature means deleting its folder (translations go with it) and its line in `i18n/messages.ts`.

---

## 10. Tests per feature

Tests sit **next to the code they test**:

```text
features/onboarding/
├── schemas/
│   ├── basic-profile-schema.ts
│   └── basic-profile-schema.test.ts       # Vitest unit test
├── lib/
│   ├── calculate-completion.ts
│   └── calculate-completion.test.ts
└── components/
    ├── onboarding-stepper.tsx
    └── onboarding-stepper.test.tsx        # Vitest + Testing Library
```

End-to-end tests are grouped by feature in `e2e/`:

```text
e2e/
├── home.spec.ts
├── services.spec.ts
└── onboarding.spec.ts
```

What each feature should test:

| Part | Test |
|---|---|
| `schemas/` | Valid and invalid inputs, Indian phone formats, translation-key messages |
| `lib/` | Every branch of pure functions |
| `components/` | Renders all states (loading, empty, error, success, demo), accessible names, user interaction |
| `actions/` | Validation failure path, API error mapping (with a mocked API client) |
| `i18n/` | `pnpm i18n:check`: `en.json` and `hi.json` have the same keys |
| Feature journey | One Playwright spec per main user journey, at phone and desktop sizes, plus an axe accessibility check |

---

## 11. Feature catalogue for Vishwakarma Kaushal

All features below are part of the current build (decision 2026-12-05). The **current milestone** is the public homepage; the others follow.

| Feature folder | What it covers | Main pages | Backend module |
|---|---|---|---|
| `home` | Homepage sections: hero, how it works, why us, provider call-to-action | `/` | *(static)*, **current milestone** |
| `services` | Service categories and sub-services | `/`, `/services`, `/services/[slug]` | Catalog |
| `providers` | Public provider cards, profiles, featured providers, the search **results** list and `searchProviders` query | `/services/[slug]`, `/providers/[id]` | Discovery |
| `search` | The search **form** (location + service) and filter state in the URL; it navigates, `providers` shows results | hero, `/services/[slug]` | Discovery |
| `auth` | Phone number + OTP login (fixed code `010101` for now), logout, current user | `/login` | Auth, Users |
| `addresses` | Saved addresses (customer and provider) | `/customer/addresses`, booking forms | Users |
| `onboarding` | Provider registration: 5 steps, draft saving, document upload, submit | `/provider/onboarding/[step]` | Provider onboarding |
| `provider-workspace` | Provider's dashboard, profile, services and prices, work photos, availability switch | `/provider/…` | Provider onboarding |
| `admin-verification` | Review queue, application detail, document viewer, approve / reject / request changes, suspend | `/admin/applications/…` | Admin verification |
| `admin-catalog` | Manage service categories, regions and evidence types | `/admin/categories`, `/admin/regions` | Catalog, Verification |
| `customer-account` | Customer profile, language preference | `/customer/…` | Users |
| `service-requests` | Create a request, open requests for providers, send and compare quotations | `/customer/requests/…`, `/provider/requests/…` | Service requests & quotations |
| `bookings` | Direct booking, booking from a quotation, status changes, cancellation | `/customer/bookings/…`, `/provider/jobs/…` | Bookings |
| `reviews` | Rate a completed booking, show provider reviews, admin hiding | profile, bookings | Reviews & complaints |
| `complaints` | Raise a complaint on a booking; admin complaint queue | bookings, `/admin/complaints` | Reviews & complaints |
| `notifications` | In-app notification list and unread badge (SMS/WhatsApp/push later) | all areas | Notifications |

Not features (they live elsewhere):
- **Site header, footer, mobile navigation, area shells** → `components/layout/`
- **Language switcher, demo badge, empty state, section heading** → `components/shared/`
- **Legal pages** (`/privacy`, `/terms`) → content pages in `app/[locale]/(public)/` with text from translations

---

## 12. Worked examples

### 12.1 A simple feature: `home` (current milestone)

Mostly static sections, no API calls, no forms.

```text
features/home/
├── components/
│   ├── hero-section.tsx             # Server: heading, tagline, renders <SearchForm> from features/search
│   ├── how-it-works.tsx             # Server
│   ├── how-it-works-step.tsx        # Server: one step card
│   ├── why-vishwakarma-kaushal.tsx  # Server
│   └── provider-cta.tsx             # Server: "Register as a professional"
├── data/
│   ├── how-it-works-steps.ts        # icon + translation key per step
│   └── value-points.ts              # "Why us" points
├── types/
│   └── home-section.ts              # StepItem, ValuePoint
├── i18n/
│   ├── en.json                      # hero, howItWorks, whyUs, providerCta
│   └── hi.json
└── index.ts
```

No `queries/`, `actions/`, `schemas/`, `hooks/`, `lib/` or `config/`: they aren't needed yet, so they don't exist.

The search form itself belongs to the `search` feature (it is reused on category pages), so `home` only places it in the hero:

```text
features/search/
├── components/
│   └── search-form.tsx              # "use client": location + service inputs, writes filters to the URL (no maps API)
├── lib/
│   └── search-params.ts             # parse and build ?service=&location= safely
├── i18n/
│   ├── en.json
│   └── hi.json
└── index.ts
```

### 12.2 A data feature: `providers`

```text
features/providers/
├── components/
│   ├── provider-card.tsx
│   ├── provider-status-badge.tsx    # exported for admin-verification
│   ├── featured-providers.tsx       # homepage section
│   └── provider-profile.tsx
├── queries/
│   ├── get-featured-providers.ts    # uses demo data until the API exists
│   ├── get-provider-profile.ts
│   └── search-providers.ts
├── types/
│   └── provider-summary.ts
├── data/
│   └── demo-providers.ts            # isDemo: true on every record
├── lib/
│   └── format-price-range.ts
├── config/
│   ├── routes.ts                    # providerProfilePath(id)
│   └── cache-tags.ts                # providerTag(id)
├── i18n/
│   ├── en.json                      # card, profile, status labels
│   └── hi.json
├── index.ts                         # ProviderCard, ProviderStatusBadge, FeaturedProviders, types
└── server.ts                        # getFeaturedProviders, getProviderProfile, searchProviders
```

During the demo phase, `get-featured-providers.ts` returns `demo-providers.ts` data. When the API exists, only that query changes. Components and pages stay the same.

### 12.3 A full feature: `onboarding`

```text
features/onboarding/
├── components/
│   ├── onboarding-layout.tsx
│   ├── onboarding-stepper.tsx
│   ├── steps/
│   │   ├── basic-profile-form.tsx        # "use client"
│   │   ├── community-details-form.tsx    # "use client"
│   │   ├── documents-form.tsx            # "use client"
│   │   ├── services-form.tsx             # "use client"
│   │   └── experience-rates-form.tsx     # "use client"
│   ├── document-upload-field.tsx         # "use client": presigned upload with progress
│   └── review-summary.tsx
├── hooks/
│   └── use-document-upload.ts
├── queries/
│   ├── get-onboarding-draft.ts
│   └── get-verification-requirements.ts  # required evidence comes from the API (policy not final)
├── actions/
│   ├── save-basic-profile.ts
│   ├── save-community-details.ts
│   ├── request-upload-url.ts
│   ├── confirm-upload.ts
│   ├── save-services.ts
│   ├── save-experience-rates.ts
│   └── submit-application.ts
├── schemas/
│   ├── basic-profile-schema.ts
│   ├── community-details-schema.ts
│   ├── services-schema.ts
│   └── experience-rates-schema.ts
├── types/
│   └── onboarding-draft.ts
├── lib/
│   └── calculate-completion.ts
├── config/
│   ├── steps.ts                          # ONBOARDING_STEPS
│   ├── limits.ts                         # MAX_WORK_PHOTOS, MAX_DOCUMENT_SIZE_MB
│   └── routes.ts                         # onboardingStepPath(step)
├── i18n/
│   ├── en.json                           # steps, forms, validation, review
│   └── hi.json
├── index.ts                              # OnboardingLayout, OnboardingStepper, types, schemas
├── server.ts                             # getOnboardingDraft, getVerificationRequirements
└── actions.ts                            # only if another feature needs to call an onboarding action
```

The step forms call their actions through relative imports (`../../actions/save-basic-profile`), so `actions.ts` is needed only when code **outside** the feature calls an action.

---

## 13. "Where does this code go?" decision guide

```mermaid
flowchart TD
    Q1{Is it a route, layout,<br/>or page metadata?}
    Q1 -->|Yes| A1[app/]
    Q1 -->|No| Q2{Does it know about a product<br/>concept: providers, bookings,<br/>categories, onboarding…?}
    Q2 -->|No| Q3{Is it UI?}
    Q3 -->|Yes, a primitive| A2[components/ui/]
    Q3 -->|Yes, page chrome| A3[components/layout/]
    Q3 -->|Yes, generic pattern| A4[components/shared/]
    Q3 -->|No, a hook| A5[hooks/]
    Q3 -->|No, a helper| A6[lib/]
    Q2 -->|Yes| Q4{Which feature<br/>owns that concept?}
    Q4 --> A7["features/&lt;owner&gt;/<br/>then pick the subfolder:<br/>components · hooks · queries · actions<br/>schemas · types · data · lib<br/>config · i18n"]
```

Quick examples:

| Code | Goes in |
|---|---|
| `Button` with variants | `components/ui/button.tsx` |
| Site header with logo and nav | `components/layout/site-header.tsx` |
| "Demo profile" badge | `components/shared/demo-badge.tsx` |
| `formatPaise(25000)` → "₹250" | `lib/format-paise.ts` |
| Provider card | `features/providers/components/provider-card.tsx` |
| Zod schema for the community details step | `features/onboarding/schemas/community-details-schema.ts` |
| Approve-provider Server Action | `features/admin-verification/actions/approve-provider.ts` |
| List of homepage "How it works" steps | `features/home/data/how-it-works-steps.ts` |
| Onboarding step order and photo limit | `features/onboarding/config/steps.ts`, `config/limits.ts` |
| Homepage hero title in Hindi | `features/home/i18n/hi.json` |
| "Save" / "Continue" button text used everywhere | `messages/{en,hi}.json` → `common` |
| Typed API client | `services/api/server-client.ts` |
| Environment variable validation | `config/env.ts` (app root, not a feature) |

---

## 14. Adding a new feature: checklist

1. **Name it** after the capability, in kebab-case (`service-requests`). Check the [catalogue](#11-feature-catalogue-for-vishwakarma-kaushal); add a row if it's new.
2. **Create `features/<name>/`** with only the subfolders you need right now.
3. **Add translations**: create `features/<name>/i18n/en.json` and `hi.json` (English text in `hi.json` until a reviewed translation exists), and register both in `i18n/messages.ts` under the feature's namespace.
4. **Define types and schemas first**, then queries/actions, then components.
5. **Export deliberately** from `index.ts` (UI and definitions), `server.ts` (queries) and `actions.ts` (actions used outside the feature). Export nothing "just in case".
6. **Add the route(s)** in `app/[locale]/…` as thin pages that compose the feature.
7. **Handle all states**: loading, empty, error, success (and demo, if applicable).
8. **Write tests** next to the code, plus a Playwright spec in `e2e/<name>.spec.ts` for the main journey.
9. **Run checks**: `pnpm lint`, `pnpm typecheck`, `pnpm test`, `pnpm build`.

---

## 15. Naming conventions

| Thing | Convention | Example |
|---|---|---|
| Feature folder | kebab-case noun | `admin-verification` |
| File names | kebab-case | `provider-card.tsx`, `get-provider-profile.ts` |
| Components | PascalCase, named export | `export function ProviderCard` |
| Hooks | `use-…` file, `useX` function | `use-document-upload.ts` → `useDocumentUpload` |
| Queries | `get-…` / `search-…` | `getProviderProfile` |
| Actions | verb first | `saveBasicProfile`, `approveProvider`, `submitApplication` |
| Schemas | `…-schema.ts`, `…Schema` | `basicProfileSchema` |
| Types | PascalCase noun | `ProviderSummary`, `OnboardingDraft` |
| Demo data | `demo-….ts`, `DEMO_…` | `demo-providers.ts` → `DEMO_PROVIDERS` |
| Constants | `SCREAMING_SNAKE_CASE` | `ONBOARDING_STEPS` |
| Config files | one concern per file, kebab-case | `config/query-keys.ts`, `config/limits.ts` |
| Translation files | `i18n/en.json`, `i18n/hi.json` in the feature | `features/home/i18n/hi.json` |
| Translation namespace | feature folder name, camelCase | `onboarding`, `adminVerification` |
| Translation keys | camelCase, grouped by component or section | `hero.title`, `steps.basicProfile` |
| Tests | same name + `.test.ts(x)`; e2e `<feature>.spec.ts` | `provider-card.test.tsx` |

---

## 16. Rules enforced by tooling

These rules are checked by ESLint (`eslint-plugin-boundaries` or `no-restricted-imports`), so mistakes fail `pnpm lint`:

| Rule | Why |
|---|---|
| `components/`, `hooks/`, `lib/` may not import from `features/` or `app/` | Shared code stays product-agnostic |
| Code outside a feature may import it only via `@/features/<name>`, `@/features/<name>/server` or `@/features/<name>/actions` | Feature internals stay private |
| Files inside a feature may not import their own entry files | Prevents circular imports |
| No circular imports between features | Keeps dependencies understandable |
| `features/*/data/demo-*` may not be imported from `services/` | Demo data never mixes with real API code |
| Files with `"use client"` may not import any feature `index.ts` or `server.ts` (type-only imports allowed) | Keeps Server Components and server code out of the browser bundle (`server.ts` is also guarded by `server-only`) |

When a rule gets in the way, that usually means a boundary is in the wrong place. Discuss and update this document rather than disabling the rule.
