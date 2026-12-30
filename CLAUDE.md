# Vishwakarma Kaushal (विश्वकर्मा कौशल): Claude Code Project Instructions

## 1. Product context

Vishwakarma Kaushal is a community-focused service marketplace. Customers from any community may discover and hire professionals. Only approved Vishwakarma community members may register as service providers.

**Brand:** Vishwakarma Kaushal (विश्वकर्मा कौशल)  
**Tagline:** Celebrating skills, craftsmanship and professional excellence. (Hindi: कौशल, कारीगरी और पेशेवर उत्कृष्टता का सम्मान।)  
**Domain:** `vishwakarmakaushal.com`

**Product-facing names:**
- Customer website: Vishwakarma Kaushal
- Provider portal: Vishwakarma Kaushal Professional
- Admin portal: Vishwakarma Kaushal Admin
- Future mobile apps: Vishwakarma Kaushal

Use the full brand name in customer-facing interfaces. "VK" may be used as a compact internal mark or icon only when space is constrained; do not replace the full brand name in primary headings or marketing copy. Keep the English and Hindi brand names consistent wherever bilingual branding is shown.

**Initial platform:** Mobile-first responsive web application  
**Future platforms:** Android and iOS apps using React Native + Expo

The product is inspired by service marketplaces such as Urban Company, but focuses on helping Vishwakarma skilled professionals find customers and grow their businesses.

## 2. Repository layout

```text
/
├── CLAUDE.md
├── README.md
├── frontend/
│   ├── web/        # Next.js web application: ALL web code lives here
│   ├── mobile/     # Expo app (future; placeholder README only until the mobile milestone)
│   └── packages/   # code shared by web and mobile (future; placeholder README only)
├── backend/        # .NET Minimal API, tests, and SQL migrations
├── docs/           # Product, architecture, design, API, legal, and operations docs
└── .github/
    └── workflows/  # CI (when introduced)
```

- `frontend/web/` and `backend/` are independent projects with their own tooling. Run web commands from `frontend/web/` and backend commands from `backend/`.
- Do not place web code outside `frontend/web/` or backend code outside `backend/`.
- `frontend/web/` is a standalone pnpm project for now. When the mobile app starts, turn `frontend/` into a pnpm workspace and move only genuinely shared code (types, Zod schemas, constants, translations) into `frontend/packages/`. Do not create shared packages ahead of time.
- Create folders only when they have content. Do not scaffold empty placeholder trees.

## 3. Technology decisions

### Version policy
- Always use the **latest stable** release of every tool and library. Never use canary, beta, RC, or preview builds.
- The versions below were verified as the latest stable releases on 2026-12-05. When adding a dependency, check the current version (`pnpm view <pkg> version` or NuGet) and do not downgrade below these baselines.
- If a latest major version is incompatible with another required tool, use the newest compatible version, document the reason in this file, and mention it in the task summary.
- Commit lockfiles. Pin runtime and package-manager versions in the repository (`.nvmrc`, `engines`, `packageManager`, `global.json`).

### General tooling
- Git with Conventional Commits (`feat:`, `fix:`, `chore:`, `docs:` …)
- Node.js 26 LTS
- .NET SDK 11

### Web (`frontend/web/`)
- pnpm 12
- Next.js 16 (App Router, Turbopack, React Server Components)
- React 19
- TypeScript 7 (strict mode)
- Tailwind CSS 4 (CSS-first configuration with `@theme` tokens)
- shadcn/ui (latest CLI) where appropriate
- Lucide React icons
- React Hook Form 7 + Zod 4 (`@hookform/resolvers`) for forms
- TanStack Query 5 for server state once API integration is introduced
- next-intl 4 for internationalization (English and Hindi; see section 7)
- `openapi-typescript` + `openapi-fetch` for typed API clients generated from the backend's OpenAPI document (once the API exists)
- `server-only` to keep server code out of the browser bundle
- `eslint-plugin-boundaries` (or equivalent rules) to enforce the feature import rules
- ESLint 10 (flat config with Next.js rules) + Prettier 3 (with the Tailwind plugin)
- Vitest 5 + Testing Library for unit and component tests
- Playwright for end-to-end, responsive (mobile, tablet, desktop), and accessibility smoke tests

Next.js 16 has breaking changes compared with older versions. Before writing Next.js code, read the relevant guide in `frontend/web/node_modules/next/dist/docs/` and follow deprecation notices from the installed version.

### Backend (`backend/`, future implementation)
- .NET 11 / C# 15, ASP.NET Core **Minimal APIs**. .NET 11 is supported to November 2028, the same date as .NET 10 LTS. Move to .NET 12 LTS after it ships.
- Clean Architecture
- PostgreSQL 19 + PostGIS 3.7 (both stable; verified 2026-12-05 via the official `postgis/postgis:19-3.7` image). The schema uses no 19-only features, so it also runs on PostgreSQL 18 if the chosen hosting provider has not adopted 19 yet.
- Npgsql + Dapper for data access, with parameterized SQL only
- Plain, version-controlled SQL migration files, run by **FluentMigrator** (`Execute.EmbeddedScript`) **automatically at API startup** under a PostgreSQL advisory lock, using a separate migrator connection. The API stops if a migration fails. Migrations are forward-only.
- Development seed data: `backend/database/seeds/*.sql`, idempotent, run at startup only when `Database:SeedDevelopmentData` is true (Development); never enabled in Production (startup fails). Local admin: `+919999999999`, OTP `010101`, all roles
- Health: `/health` (liveness) and `/health/ready` (database connection + no pending migrations; 503 otherwise)
- Built-in OpenAPI document generation (`Microsoft.AspNetCore.OpenApi`)
- Built-in Minimal API validation, `ProblemDetails` error responses, rate limiting, and `ILogger` structured logging
- Phone OTP login (OTP vendor selected through configuration). The API owns authentication and issues **JWT for web and mobile**: 15-minute ES256 access token + rotating 30-day refresh token. The website receives both as `httpOnly` cookies (never readable by JavaScript); the mobile app stores them in secure storage. A per-user `security_stamp` gives instant revocation
- xUnit v3 for tests. Integration tests run against a real local PostgreSQL + PostGIS test database (`vishwakarma_kaushal_test`); no Docker (decision 2026-12-05)
- Local development: PostgreSQL 18.7 + PostGIS 3.7 installed natively on Windows (winget + PostGIS bundle); configuration comes from `appsettings.Development.json` (local user `postgres`, password `postgress`, local only; never reuse it on a server). The API creates the database on first start in Development, and migrations use the same connection string unless `ConnectionStrings:Migrations` is set. Servers set `ConnectionStrings__Database` through environment variables or a secret store, never in committed files. PostgreSQL 19 is the target once winget/hosting support it

Do not introduce:
- Entity Framework Core
- MVC controllers (use Minimal API endpoints)
- MediatR, AutoMapper, or similar libraries. Use plain handler/service classes and explicit mapping.

### Infrastructure (future implementation)
- AWS S3 for private document and image storage. Until then (decision 2026-12-06) files go to local disk through the same `IFileStorage` port (`Storage:Provider=Local`, `Storage:LocalPath=App_Data/uploads`, git-ignored); files are only served by authorized API endpoints, never as public URLs
- Firebase Cloud Messaging for push notifications
- Maps/geocoding provider selected through configuration
- OTP/SMS provider selected through configuration
- Hosting target: not yet decided

Do not add backend, database, payment, map, OTP, or cloud integrations to a frontend milestone unless explicitly requested.

## 4. Architecture principles

- Keep the web product (public, customer, provider, admin) in one Next.js application in `frontend/web/`.
- Separate public, customer, provider, and admin experiences by route and layout boundaries.
- Keep components small, focused, and reusable.
- Prefer composition over large components with many conditional branches.
- Separate presentation from data access and business logic.
- Keep shared UI primitives in a shared component area and domain-specific components near their feature.
- Use TypeScript types for component props, API contracts, and domain models.
- Avoid `any`; use `unknown` and narrow types when necessary.
- Avoid premature abstraction. Extract a component or class when it has a clear responsibility or is reused.
- Keep demo data separate from production service/API code.
- Clearly label demo content. Never imply fictional providers are real or verified.
- Do not hardcode business rules that are still undecided.

## 5. Web structure (`frontend/web/`)

Adapt to the existing code rather than replacing it blindly.

```text
frontend/web/
  package.json
  .nvmrc
  next.config.ts
  proxy.ts              # locale detection + optimistic auth redirect
  messages/             # shared translations (common, layout, errors, validation): en.json, hi.json
  e2e/                  # Playwright tests, one spec per feature journey
  public/
  app/
    [locale]/
      (public)/         # homepage, service pages, about, legal
      (auth)/           # login, OTP verification
      customer/
      provider/
      admin/
      layout.tsx
    globals.css         # Tailwind 4 @theme design tokens
  components/
    ui/                 # low-level reusable primitives
    layout/             # header, footer, navigation, shells
    shared/             # cross-feature generic components
  features/
    <feature-name>/     # one folder per product capability, e.g. home, search, services, providers
      components/ hooks/ queries/ actions/ schemas/ types/ data/ lib/ config/ i18n/   # only what it needs
      index.ts          # public: components, types, schemas, config
      server.ts         # public: server-only queries
      actions.ts        # public: Server Actions used outside the feature
  hooks/                # generic hooks
  lib/                  # generic helpers
  services/api/         # typed API clients: server, public, browser (once a backend exists)
  types/                # app-wide types
  config/               # env validation, site settings
  i18n/                 # next-intl routing, request config, message registry
```

Feature rules in short:
- Pages in `app/` are thin and only compose features.
- Code outside a feature imports it only through `index.ts`, `server.ts` or `actions.ts`.
- Client Components never import a feature `index.ts` or `server.ts` (type-only imports are fine); they use relative imports inside their feature and `actions.ts` for actions.
- Every product concept has one owning feature; other features import from the owner instead of copying.

If the code already uses a different sensible structure, preserve it and explain the choice.

The full web design (rendering, API access, auth, state, forms, i18n, security, testing) is in `docs/architecture/web-architecture.md`. What a feature folder contains and how features interact is in `docs/architecture/web-feature-structure.md`. Read both before web work and keep them updated when decisions change.

## 6. Backend structure (`backend/`)

Clean Architecture with Minimal APIs. Dependencies point inward: Api → Application → Domain, and Infrastructure → Application.

The full design (patterns, error handling, auth, data access, file storage, API conventions) is in `docs/architecture/backend-api-architecture.md`. The database (schemas, tables, constraints, indexes, lifecycles, retention, migration order) is in `docs/architecture/database-design.md`. Read both before backend work and keep them updated when decisions change.

```text
backend/
  VishwakarmaKaushal.slnx
  global.json                       # pins the .NET SDK
  Directory.Build.props             # shared settings: nullable, warnings as errors, analyzers
  Directory.Packages.props          # central NuGet package versions
  src/
    VishwakarmaKaushal.Api/         # composition root
      Endpoints/                    # ALL endpoints: one file per feature (AuthEndpoints.cs, MeEndpoints.cs, HealthEndpoints.cs, …)
      Auth/                         # JWT bearer setup, permission policies, cookies, CSRF, ICurrentUser
      Errors/                       # Error → ProblemDetails mapping
      OpenApi/                      # OpenAPI document + Swagger UI (Development)
      Program.cs
    VishwakarmaKaushal.Application/ # use cases, handlers, interfaces (ports), DTOs, validation
      Auth/
      Providers/
      Verification/
      Catalog/
    VishwakarmaKaushal.Domain/      # entities, value objects, enums, domain rules; no dependencies
    VishwakarmaKaushal.Infrastructure/ # Dapper repositories, Npgsql, JWT/refresh tokens, S3, FCM, OTP, maps adapters, background jobs
  tests/
    VishwakarmaKaushal.Domain.Tests/
    VishwakarmaKaushal.Application.Tests/
    VishwakarmaKaushal.IntegrationTests/   # WebApplicationFactory + local PostgreSQL test database
    VishwakarmaKaushal.ArchitectureTests/  # enforces the dependency rule
  database/
    migrations/                     # 0001_create_users.sql, 0002_…; never edit an applied migration
    seeds/                          # development seed data only; never real personal data
```

Minimal API rules:
- Every endpoint lives in `src/VishwakarmaKaushal.Api/Endpoints/`, one file per feature named `<Feature>Endpoints.cs`, namespace `VishwakarmaKaushal.Api.Endpoints`. The file holds an `internal static class` with a `Map<Feature>Endpoints(this RouteGroupBuilder api)` extension, the private handler methods, and that feature's request/response records. `Program.cs` only calls `api.Map<Feature>Endpoints()` on the `/api/v1` group.
- Cross-cutting API code stays outside `Endpoints/`: `Auth/` (authentication, permission policies, cookies, CSRF, current user), `Errors/` (Problem Details), `OpenApi/` (Swagger).
- Swagger UI is at `/swagger` in Development (OpenAPI document at `/openapi/v1.json`). Use its Authorize button with the `accessToken` from `POST /api/v1/auth/otp/verify`.
- Endpoints are thin: bind the request, call an Application handler, and map the result. No SQL or business logic in endpoints.
- Return `TypedResults` with explicit result types so OpenAPI stays accurate.
- Version the API through the route prefix (`/api/v1`).
- Authorize by **permission**, never by role name: `RequireAuthorization(Permissions.X)` per group or endpoint. Roles are data (`roles` + `role_permissions`); adding a role needs no code change. A new permission needs a constant in `Permissions` plus a migration row. Never rely on the client to hide actions.
- Check resource ownership in the Application layer to prevent insecure direct object references.
- Return errors as `ProblemDetails`. Do not leak exception details outside development.
- Pass `CancellationToken` through to all I/O.
- Configuration comes from `appsettings` + environment variables + user secrets in development. Never commit secrets.
- Keep instances stateless (self-contained JWTs, refresh tokens in PostgreSQL, files in S3, shared signing keys from the secret store) so the API can scale out.
- Every foreign key and frequently filtered or sorted column gets an index in the same migration as the query that needs it.

## 7. Design system and visual direction

The visual design should feel like a polished, modern Indian service marketplace, not a generic admin template or a traditional community directory.

Initial palette:
- Navy: `#172554`
- Secondary navy: `#1E3A8A`
- Saffron/gold accent: `#F59E0B`
- Accent hover: `#D97706`
- Page background: `#F8FAFC`
- Surface: `#FFFFFF`
- Primary text: `#0F172A`
- Secondary text: `#64748B`
- Border: `#E2E8F0`
- Success: `#16A34A`
- Error: `#DC2626`

Use the palette through design tokens. Tailwind CSS 4 `@theme` variables in `globals.css` are the single source of tokens. Do not scatter raw color values throughout components.

Typography:
- Inter for Latin text and Noto Sans Devanagari for Hindi, both loaded through `next/font`. Inter has no Devanagari glyphs, so the font stack must include both.
- Establish consistent heading, body, caption, and label styles.

Internationalization:
- English is the default locale. Hindi (`hi`) is supported from the start.
- All user-facing text goes through next-intl. Each feature keeps its own translations in `features/<name>/i18n/en.json` and `hi.json`; shared text lives in the app-level `messages/` folder. Do not hardcode UI strings in components.
- If a Hindi translation is not yet reviewed, use the English text and track it. Never machine-translate content and present it as final.

Visual principles:
- Mobile-first layout and spacing.
- Large, touch-friendly controls.
- Clear hierarchy and concise copy.
- Consistent radii, shadows, borders, and spacing.
- Restrained use of gradients and animation.
- Strong contrast and accessible focus states.
- Avoid excessive decoration and crowded layouts.
- Use responsive grids and flexible containers.
- Optimize images and avoid layout shifts.

Responsive baseline:
- Support screens from 320px wide upward.
- Test mobile, tablet, laptop, and desktop layouts.
- Do not rely on hover for essential interactions.
- Mobile navigation must be usable with touch and keyboard.

## 8. Reusable component rules

Build components with one clear purpose and a small, explicit prop interface.

Examples:
- `Button`: variants, sizes, loading and disabled states.
- `Input`: label, hint, error, required and accessible associations.
- `Card`: surface/container composition, not a page-specific mega-component.
- `Badge`: status and category display.
- `SectionHeading`: consistent section title and supporting copy.
- `ServiceCategoryCard`: category-specific composition using reusable primitives.
- `ProviderCard`: provider summary with explicit demo/verified state.
- `SiteHeader`, `MobileNavigation`, and `SiteFooter`: shared layout components.

Guidelines:
- Do not create a component for every `<div>`.
- Do not create giant components containing an entire page and all its sections.
- Avoid prop drilling through many layers; use composition or a suitable context only when justified.
- Avoid boolean-prop explosions such as `isHome`, `isAdmin`, `isCompact`, `isSpecial`.
- Prefer clear variants or separate focused components.
- Keep components accessible: semantic elements, labels, keyboard support, visible focus states, and appropriate ARIA only when needed.
- Use `children` for composable content.
- Keep styling consistent through design tokens and shared variants.
- Do not duplicate markup/styles across pages when a shared component is appropriate.

## 9. Product rules

### Roles
1. Customer: anyone may register and book services.
2. Service provider: must be a Vishwakarma community member and must be approved before offering services.
3. Admin: manages verification, users, categories, bookings, complaints, and platform operations.
4. Super Admin (decision 2026-12-29): everything an admin can do, and the only role that adds or removes admins, manages roles, changes settings and blocks admins. See `docs/architecture/database-design.md` §4.1.

### Provider verification
- Provider approval is required before listing services or receiving customer work.
- Do not assume Aadhaar is proof of community membership.
- Evidence (decision 2026-12-05): the **full Aadhaar card is required** as identity evidence; all other evidence types are optional. The rules live as data in `evidence_types`, never in code.
- Full Aadhaar files need the extra controls in `docs/architecture/database-design.md` §14.1. Never store, extract or log the Aadhaar number. Legal review is pending before launch.
- Beyond the evidence rules, the eligibility policy is not finalized; do not invent eligibility rules.
- Verification evidence must be private and accessible only to authorized reviewers.
- Never expose identity or verification documents through public URLs.

### Marketplace workflow
Support service requests and quotations as well as bookings. Work such as welding, carpentry, fabrication, and construction may need inspection and a quotation before a final price can be set.

Scope (decision 2026-12-05): the full marketplace is one build, with no later phase. That covers discovery, provider verification, service requests, quotations, direct bookings, reviews, complaints, and in-app notifications. Deferred: SMS/WhatsApp/push delivery, chat, and payments.

### Other product decisions (2026-12-05)
- Customer and provider see each other's phone number and exact address **only after a booking is confirmed**.
- Reviews are **published immediately**; admins can hide abusive ones.
- Verification documents are **never deleted** (decision 2026-12-09, replaces the earlier 90-day rule): not after the final decision, not on reapplication, not on account deletion. Do not build clean-up jobs that remove them. The audit log is kept for 3 years.
- Service categories: 16 trades and 86 services in `docs/product/service-categories.md`. Hindi names are drafts until reviewed.

### OTP (current decision)
- Login uses a **fixed OTP `010101`** through configuration (`Otp:Generator=Fixed`), and no SMS is sent. `010101` is always accepted at verify (decision 2026-12-06): no prior request needed, no expiry, not single use. Wrong codes are still rejected. The request endpoint and its rate limits are unchanged.
- The API must **refuse to start in the Production environment** while the fixed code is enabled.
- Replacing it with an SMS/WhatsApp vendor later is a configuration and adapter change only.

### Unfinalized decisions
Do not hardcode:
- Launch geography
- Eligibility policy beyond the evidence rules
- OTP/SMS/WhatsApp vendor (fixed code until then)
- Payment gateway
- Commission percentage (built 2026-12-27 as admin settings `commission.*`: 5% individual, 4% business, min ₹20, max ₹2,000, due in 3 days with a reminder 1 day before; see `docs/architecture/commission.md`. Change the values in Settings, never in code)
- Subscription pricing
- Cancellation/refund policy

Represent configurable business rules through configuration or clearly documented placeholders.

## 10. Accessibility, performance, and SEO

- Use semantic HTML and accessible form labels.
- Ensure keyboard navigation and visible focus.
- Respect reduced-motion preferences.
- Use Next.js image/font optimizations where appropriate.
- Prefer Server Components by default; use Client Components only for interaction/state that requires them.
- Avoid unnecessary client-side JavaScript.
- Add loading, empty, error, and success states for data-driven screens.
- Public pages should have meaningful titles, descriptions, and social metadata.
- Do not claim SEO or accessibility compliance without checking.

## 11. Security and data handling

- Never commit secrets, credentials, API keys, or real personal data.
- Use environment variables and provide `.env.example` (web) with placeholder values only. Backend: the only credential allowed in a committed file is the **local development** database password in `appsettings.Development.json` (`postgress`, localhost only). Every server credential comes from environment variables or a secret store.
- Validate input on the server; client validation is not a security boundary.
- Enforce authorization on the server, not only by hiding UI.
- Protect against insecure direct object references.
- Use parameterized SQL with Dapper; never build SQL from string concatenation.
- Login is phone OTP. If passwords are ever introduced (e.g. for admins), hash them with ASP.NET Core Identity's `PasswordHasher` or Argon2id.
- Keep private documents in private storage with controlled, short-lived access.
- Avoid logging OTPs, passwords, tokens, or sensitive identity data.

## 12. Coding workflow

For every task:

1. Inspect the repository, package scripts, conventions, and current implementation.
2. Read this file and any relevant project docs in `docs/`.
3. State a short implementation plan before making broad changes.
4. Make the smallest coherent change.
5. Reuse existing components and patterns where suitable.
6. Keep components focused and reusable.
7. Add or update tests when the project has a test setup.
8. Run the relevant checks:
   - Web (from `frontend/web/`): `pnpm lint`, `pnpm typecheck`, `pnpm test`, `pnpm build`, and `pnpm test:e2e` where relevant.
   - Backend (from `backend/`): `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`.
9. Fix errors caused by the changes.
10. Summarize files changed, behavior implemented, checks run, and remaining gaps.

Never claim a command passed unless it was actually run and succeeded.

Do not overwrite working files or replace the project structure without first understanding the existing repository.

## 13. Current milestone

The immediate milestone is the responsive public homepage and shared design system, in `frontend/web/` only.

Implement in this order:
1. Inspect the repository. If `frontend/web/` does not exist, scaffold it with the latest Next.js 16 (`create-next-app`, pnpm, TypeScript, Tailwind, ESLint, App Router).
2. Confirm framework and dependency versions against the version policy in section 3.
3. Set up project tooling: scripts (`typecheck`, `test`, `test:e2e`, `i18n:check`), Prettier, Vitest, Playwright, and the ESLint import-boundary rules.
4. Configure design tokens, global styles, fonts, and next-intl (English + Hindi, per-feature `i18n/` folders).
5. Create/reuse shared UI primitives.
6. Build responsive site header and footer.
7. Build homepage hero with location and service search UI (static input only; no maps or geocoding API).
8. Build service category section.
9. Build How It Works section.
10. Build Why Vishwakarma Kaushal section.
11. Build featured professionals using clearly marked demo data.
12. Build provider registration call-to-action.
13. Test mobile, tablet, and desktop layouts.
14. Run lint, type checks, tests, `i18n:check`, and production build.

Do not start the backend, authentication, database integration, payment processing, or admin workflows as part of this milestone unless requested.

## 14. Definition of done

A task is complete only when:
- The requested behavior is implemented.
- Components are appropriately small and reusable.
- Responsive behavior is checked.
- Accessibility basics are addressed.
- No unrelated code was changed unnecessarily.
- Relevant checks have been run.
- Any limitations or unimplemented integrations are clearly stated.
