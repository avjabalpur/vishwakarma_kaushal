# Backend API Architecture

**Status:** Draft for discussion  
**Last updated:** 2026-12-05  
**Applies to:** `backend/` (.NET 11 Minimal API)

This document explains how the Vishwakarma Kaushal API is designed: the architecture style, how the code is organised, the design patterns used and why, and the conventions every endpoint follows. `CLAUDE.md` holds the short rules; this document holds the reasoning and detail behind them.

---

## Contents

1. [Goals](#1-goals)
2. [System context](#2-system-context)
3. [Clean Architecture explained](#3-clean-architecture-explained)
4. [Solution structure](#4-solution-structure)
5. [Layer by layer](#5-layer-by-layer)
6. [Request lifecycle](#6-request-lifecycle-end-to-end-example)
7. [Design patterns used](#7-design-patterns-used)
8. [Error handling](#8-error-handling)
9. [Authentication and authorization](#9-authentication-and-authorization)
10. [Data access and database](#10-data-access-and-database)
11. [Private documents and file storage](#11-private-documents-and-file-storage)
12. [API conventions](#12-api-conventions)
13. [Modules and endpoint map](#13-modules-and-endpoint-map)
14. [Cross-cutting concerns](#14-cross-cutting-concerns)
15. [Testing strategy](#15-testing-strategy)
16. [Configuration and environments](#16-configuration-and-environments)
17. [Open decisions](#17-open-decisions)
18. [Standards this design follows](#18-standards-this-design-follows)

---

## 1. Goals

| Goal | What it means in practice |
|---|---|
| **Secure by default** | Identity and verification documents never become public. Authorization is enforced on the server for every request. |
| **Easy to change** | Business rules that are not decided yet (verification policy, pricing, payments, OTP vendor) can change without rewriting the core. |
| **Testable** | Business logic can be tested without a database, web server, or cloud account. |
| **Simple** | Few moving parts. No framework magic where plain C# works. One developer should understand the whole system. |
| **Serves web and mobile** | One API for the Next.js website now and the Expo app later. |
| **Fast on slow networks** | Small JSON responses, pagination everywhere, no chatty endpoints. |

**Non-goals (for now):** microservices, event sourcing, multi-region deployment, GraphQL. A single well-structured service (a *modular monolith*) is the right size for this product.

---

## 2. System context

```mermaid
flowchart LR
    Customer([Customer<br/>browser / app])
    Provider([Provider<br/>browser / app])
    Admin([Admin<br/>browser])

    Web[Next.js web app<br/>frontend/web/]
    Mobile[Expo mobile app<br/>future]
    API[Vishwakarma Kaushal API<br/>.NET 11 Minimal API]

    DB[(PostgreSQL 19<br/>+ PostGIS 3.7)]
    S3[(AWS S3<br/>private bucket)]
    SMS[OTP / SMS vendor<br/>configurable]
    FCM[Firebase Cloud<br/>Messaging]
    Maps[Maps / geocoding<br/>configurable]

    Customer --> Web
    Provider --> Web
    Admin --> Web
    Customer -.-> Mobile
    Provider -.-> Mobile

    Web -->|HTTPS JSON| API
    Mobile -.->|HTTPS JSON| API

    API --> DB
    API -->|presigned URLs| S3
    API --> SMS
    API --> FCM
    API --> Maps
```

- The API is the **only** component that talks to the database and external services.
- The web and mobile apps never get database credentials or S3 keys. For files, they get **short-lived presigned URLs** issued by the API (see [section 11](#11-private-documents-and-file-storage)).

---

## 3. Clean Architecture explained

### 3.1 The idea in one sentence

> **Business rules sit in the middle and depend on nothing. Everything technical (web, database, SMS, storage) sits on the outside and depends on the business rules, never the other way round.**

### 3.2 The layers

```mermaid
flowchart TB
    subgraph Outer["Outer layers: technical details (replaceable)"]
        API["<b>Api</b><br/>HTTP endpoints, auth, OpenAPI,<br/>composition root"]
        INF["<b>Infrastructure</b><br/>Dapper + PostgreSQL, S3,<br/>SMS, FCM, maps"]
    end
    subgraph Inner["Inner layers: business (stable)"]
        APP["<b>Application</b><br/>use cases, handlers,<br/>ports (interfaces), DTOs"]
        DOM["<b>Domain</b><br/>entities, value objects,<br/>business rules"]
    end

    API --> APP
    INF --> APP
    APP --> DOM
    API -. "wires up (DI only)" .-> INF
```

| Layer | Answers the question | Knows about | Must NOT know about |
|---|---|---|---|
| **Domain** | *What are the rules of the business?* | Nothing outside itself | HTTP, SQL, JSON, S3, DI, frameworks |
| **Application** | *What can users do?* (use cases) | Domain | HTTP, SQL, Dapper, AWS SDK |
| **Infrastructure** | *How do we store and send things?* | Application, Domain | HTTP endpoints |
| **Api** | *How do requests come in and go out?* | Application (+ Infrastructure only to register it in DI) | SQL, business rules |

### 3.3 The dependency rule

**Source code dependencies point only inward.** An inner layer never names a type from an outer layer.

But the Application layer *needs* to save data and send SMS. How does it do that without knowing about PostgreSQL or the SMS vendor?

**Answer: Dependency Inversion.** The Application layer defines an interface (a **port**) describing what it needs. The Infrastructure layer provides a class (an **adapter**) that implements it. At startup, the Api layer connects the two through dependency injection.

```mermaid
flowchart LR
    H["SubmitProviderApplicationHandler<br/>(Application)"] -->|calls| P["IProviderRepository<br/>(interface in Application)"]
    R["DapperProviderRepository<br/>(Infrastructure)"] -.->|implements| P
    R --> PG[(PostgreSQL)]
```

The handler only knows about `IProviderRepository`. Switching databases, or using an in-memory fake in tests, needs **no change** to the handler.

### 3.4 Why Clean Architecture for this project

| Project need | How Clean Architecture helps |
|---|---|
| Verification policy, OTP vendor, payments and maps are **not decided yet** | Each is behind a port. Deciding later means writing one adapter, not refactoring the core. |
| Provider status rules must **never be bypassed** | Rules live in Domain entities, so every path (web, mobile, admin) goes through the same checks. |
| Sensitive personal data | Access rules live in one place (Application), and storage details stay out of business code. |
| Web now, mobile later | The API layer is just one delivery mechanism; the core does not care who calls it. |
| Small team | Clear boundaries tell you where every piece of code goes. |

### 3.5 What we deliberately keep simple

Clean Architecture is often over-engineered. We avoid that:

- **No MediatR.** Endpoints call handler classes directly. It's easier to read and debug, and needs no commercial licence.
- **No AutoMapper.** Mapping is explicit (`ToResponse()` methods). Mistakes surface at compile time, not at runtime.
- **No generic repository** (`IRepository<T>`). Each repository exposes only the queries its use cases need.
- **No separate read and write databases.** "CQRS-lite" means commands and queries are separate classes, but share one database.
- **Four projects, not ten.** Features are organised as **folders inside** the layers, not as separate projects.

---

## 4. Solution structure

```text
backend/
├── VishwakarmaKaushal.slnx
├── global.json                         # pins .NET SDK 11
├── Directory.Build.props               # nullable, TreatWarningsAsErrors, analyzers, LangVersion
├── Directory.Packages.props            # central NuGet versions
├── .editorconfig
├── src/
│   ├── VishwakarmaKaushal.Domain/
│   │   ├── Common/                     # Entity base, Error, Result
│   │   ├── Users/                      # User, Role, PhoneNumber (value object)
│   │   ├── Providers/                  # Provider, ProviderStatus, ProviderService, CommunityDetails
│   │   ├── Verification/               # VerificationApplication, VerificationDocument, EvidenceType
│   │   ├── Catalog/                    # ServiceCategory
│   │   ├── Requests/                   # ServiceRequest, Quotation
│   │   ├── Bookings/                   # Booking, Review, Complaint
│   │   └── Notifications/              # Notification
│   │
│   ├── VishwakarmaKaushal.Application/
│   │   ├── Common/
│   │   │   ├── Abstractions/           # ports: IUnitOfWork, IClock, ICurrentUser, IFileStorage, IOtpSender …
│   │   │   ├── Paging/                 # PageRequest, PagedResult<T>
│   │   │   └── DependencyInjection.cs  # AddApplication()
│   │   ├── Auth/
│   │   │   ├── RequestOtp/             # RequestOtpCommand, RequestOtpHandler, validator
│   │   │   └── VerifyOtp/
│   │   ├── Providers/
│   │   │   ├── SaveDraft/
│   │   │   ├── SubmitApplication/
│   │   │   ├── GetMyProfile/
│   │   │   └── IProviderRepository.cs
│   │   ├── Verification/               # admin review use cases
│   │   └── Catalog/
│   │
│   ├── VishwakarmaKaushal.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── NpgsqlConnectionFactory.cs
│   │   │   ├── UnitOfWork.cs
│   │   │   ├── TypeHandlers/           # Dapper handlers: PostGIS Point, value objects
│   │   │   └── Repositories/           # DapperProviderRepository …
│   │   ├── Storage/                    # S3FileStorage
│   │   ├── Messaging/                  # OTP/SMS adapters, FCM adapter
│   │   ├── Maps/                       # geocoding adapters
│   │   ├── Auth/                       # JWT issuing (ES256), refresh-token rotation, OTP hashing, permission cache
│   │   ├── BackgroundJobs/             # booking request expiry; clean-up of expired OTPs and refresh tokens, outbox dispatcher (future)
│   │   ├── Migrations/                 # FluentMigrator classes + startup runner (advisory lock)
│   │   └── DependencyInjection.cs      # AddInfrastructure(configuration)
│   │
│   └── VishwakarmaKaushal.Api/
│       ├── Program.cs                  # composition root only
│       ├── Endpoints/                  # ALL endpoints, one file per feature: AuthEndpoints.cs, MeEndpoints.cs,
│       │                               #   HealthEndpoints.cs … (endpoint class + handlers + request/response records)
│       ├── Auth/                       # JWT bearer setup (cookie or header), permission policies, cookies, CSRF, ICurrentUser
│       ├── Errors/                     # Result → ProblemDetails mapping
│       ├── OpenApi/                    # OpenAPI document + Swagger UI (Development)
│       └── appsettings.json
│
├── tests/
│   ├── VishwakarmaKaushal.Domain.Tests/
│   ├── VishwakarmaKaushal.Application.Tests/
│   ├── VishwakarmaKaushal.IntegrationTests/   # WebApplicationFactory + local PostgreSQL test database
│   └── VishwakarmaKaushal.ArchitectureTests/  # enforces the dependency rule
│
└── database/
    ├── migrations/                     # 0001_extensions.sql, 0002_users.sql …
    └── seeds/                          # development only, fake data
```

### Project references

| Project | References |
|---|---|
| Domain | *(none)* |
| Application | Domain |
| Infrastructure | Application, Domain |
| Api | Application, Infrastructure (Infrastructure is used **only** in `Program.cs` for DI registration) |

The **ArchitectureTests** project checks these rules automatically (e.g. "Domain has no dependency on Dapper, Npgsql, or ASP.NET Core"), so a mistaken reference fails the build instead of slipping into review.

### Why "feature folders inside layers"

Each use case gets its own folder (`Providers/SubmitApplication/`) holding the command, handler, validator, and response together. You get Clean Architecture's layer boundaries **and** the convenience of vertical slices: everything for one feature sits side by side.

---

## 5. Layer by layer

### 5.1 Domain

The heart of the system: plain C# classes with **no NuGet dependencies**.

**Contains:**
- **Entities**: objects with an identity that changes over time (`Provider`, `User`, `ServiceRequest`).
- **Value objects**: immutable values defined by their content (`PhoneNumber`, `Money`, `GeoLocation`, `ServiceArea`).
- **Enums**: `ProviderStatus`, `ApplicationStatus`, `BookingStatus`, `PricingType`.
- **Business rules**: methods on entities that enforce valid state changes.
- **Errors**: the domain's named failure cases.

**Example: the verification application state machine.** These rules live **inside** the entity, so no endpoint or admin screen can put an application into an invalid state. (All lifecycles are listed in [`database-design.md` §12](./database-design.md#12-status-lifecycles).)

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Submitted: Submit
    Submitted --> UnderReview: StartReview
    UnderReview --> Approved: Approve
    UnderReview --> Rejected: Reject (reason)
    UnderReview --> ChangesRequested: RequestChanges (note)
    ChangesRequested --> Submitted: Resubmit
```

```csharp
public sealed class VerificationApplication : Entity
{
    public ApplicationStatus Status { get; private set; } = ApplicationStatus.Draft;
    public string? DecisionReason { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }

    // Only valid transitions are possible; invalid ones return an error instead of throwing.
    public Result Submit(VerificationRequirements requirements, DateTimeOffset now)
    {
        if (Status is not (ApplicationStatus.Draft or ApplicationStatus.ChangesRequested))
            return ApplicationErrors.CannotSubmitInStatus(Status);

        if (!requirements.AreMetBy(this))           // required evidence comes from data, not code
            return ApplicationErrors.Incomplete;

        Status = ApplicationStatus.Submitted;
        SubmittedAt = now;
        return Result.Success();
    }

    public Result Approve(Guid adminId, DateTimeOffset now) { /* UnderReview → Approved */ }
    public Result Reject(Guid adminId, string reason, DateTimeOffset now) { /* reason required */ }
    // …
}
```

Approving an application also sets the provider's listing status to `approved`, in the same transaction.

Notes:
- Setters are `private`. State changes only through methods that check the rules.
- Time is **passed in** (`now`), never read with `DateTime.UtcNow` inside the domain. This keeps rules deterministic and testable.
- *Which* documents count as valid community evidence is **not** decided (see `CLAUDE.md`). So the required evidence is loaded from the `evidence_types` table by the Application layer and passed in as `VerificationRequirements`.

### 5.2 Application

Describes **what the system can do**: one class per use case.

**Contains:**
- **Commands**: requests that change state (`SubmitProviderApplicationCommand`).
- **Queries**: requests that only read (`SearchProvidersQuery`).
- **Handlers**: the class that executes one command or query.
- **Ports**: interfaces for anything external (`IProviderRepository`, `IFileStorage`, `IOtpSender`, `IClock`, `ICurrentUser`, `IUnitOfWork`).
- **DTOs**: request and response shapes for the outside world.
- **Validation** of input shape (required fields, lengths, formats).
- **Authorization checks that depend on data** ("is this the caller's own profile?").

**Example handler:**

```csharp
public sealed class SubmitProviderApplicationHandler(
    IApplicationRepository applications,
    IEvidenceTypeRepository evidenceTypes,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result> HandleAsync(CancellationToken ct)
    {
        // "me" route: the application is looked up from the signed-in user, never from a client-supplied id.
        var application = await applications.GetOpenForUserAsync(currentUser.UserId, ct);
        if (application is null)
            return ApplicationErrors.NotFound;

        var requirements = await evidenceTypes.GetRequirementsAsync(ct);
        var result = application.Submit(requirements, clock.UtcNow);
        if (result.IsFailure)
            return result;

        await applications.UpdateAsync(application, ct);   // also appends to application_events
        await unitOfWork.CommitAsync(ct);
        return Result.Success();
    }
}
```

The handler reads like the business process. It contains no SQL, no HTTP, and no S3 code, so it can be unit-tested with simple fakes.

**Ownership checks for routes with an id.** When a client sends a record id (e.g. `GET /service-requests/{id}`), the handler must confirm the caller may access that record:

```csharp
var request = await requests.GetByIdAsync(query.RequestId, ct);
if (request is null || !request.IsVisibleTo(currentUser.UserId))
    return ServiceRequestErrors.NotFound;   // 404, not 403, so we don't reveal that it exists
```

Where possible, the ownership condition goes **into the SQL** (`WHERE id = @Id AND customer_id = @UserId`), so another user's row is never even loaded.

### 5.3 Infrastructure

Implements the ports using real technology.

| Port (Application) | Adapter (Infrastructure) | Technology |
|---|---|---|
| `IProviderRepository` etc. | `DapperProviderRepository` | Npgsql + Dapper |
| `IUnitOfWork` | `UnitOfWork` | `NpgsqlTransaction` |
| `IFileStorage` | `S3FileStorage` | AWS SDK, presigned URLs |
| `IOtpCodeGenerator` | `FixedOtpCodeGenerator` (**current**: always `010101`), `RandomOtpCodeGenerator` (with a real sender) | chosen by config |
| `IOtpSender` | `NoOpOtpSender` (**current**: nothing is sent), later an SMS/WhatsApp sender | chosen by config |
| `IPushNotifier` | `FcmPushNotifier` | Firebase Admin SDK |
| `IGeocoder` | `<Vendor>Geocoder` | chosen by config |
| `ITokenService` | `JwtTokenService` | `Microsoft.IdentityModel` (ES256 access tokens, web and mobile) |
| `IRefreshTokenStore` | `DapperRefreshTokenStore` | Rotation and reuse detection |
| `IUserAccessCache` | `HybridCacheUserAccessCache` | Security stamp + permissions per user |
| `IClock` | `SystemClock` | `TimeProvider` |

Each adapter is registered in `Infrastructure/DependencyInjection.cs`. The vendor-specific ones (OTP, maps) are chosen **by configuration**, which matches the "OTP vendor not decided" rule.

### 5.4 Api

The thinnest layer: it translates HTTP into use-case calls and back.

**`Program.cs` is composition only:**

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApiAuthentication(builder.Configuration)   // JWT bearer (cookie or header) + permission policies
    .AddCors(/* web origins only, credentials allowed */)
    .AddProblemDetails()
    .AddExceptionHandler<GlobalExceptionHandler>()
    .AddValidation()                                // built-in Minimal API validation
    .AddOpenApi()
    .AddRateLimiter(options => { /* policies: "otp", "search", "default" */ })
    .AddHealthChecks()
        .AddNpgSql(/* app connection */, name: "database", tags: ["ready"])
        .AddCheck<MigrationHealthCheck>("migrations", tags: ["ready"]);

var app = builder.Build();

await app.Services.MigrateDatabaseAsync();   // FluentMigrator under an advisory lock; throws (stops the API) on failure

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();          // after auth, so limits can be per user as well as per IP

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapHealthChecks("/health", new() { Predicate = _ => false });                        // liveness: process is up
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready"),  // database + migrations
                                             ResponseWriter = HealthResponseWriter.WriteAsync });

var v1 = app.MapGroup("/api/v1");
v1.MapAuthEndpoints();
v1.MapCatalogEndpoints();
v1.MapProviderEndpoints();
v1.MapAdminVerificationEndpoints();

app.Run();
```

**One endpoint file per feature:**

```csharp
public static class ProviderEndpoints
{
    public static RouteGroupBuilder MapProviderEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/providers/me")
            .WithTags("Providers")
            .RequireAuthorization(Permissions.VerificationApply);

        group.MapPost("/submit", SubmitAsync)
            .WithName("SubmitProviderApplication")
            .WithSummary("Submit the provider application for admin review");

        return api;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> SubmitAsync(
        SubmitProviderApplicationHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(ct);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblem();
    }
}
```

Endpoint rules:
- **Thin**: bind input, call one handler, map the result. Nothing else.
- **`TypedResults` + `Results<…>`** so the OpenAPI document lists every possible response.
- **Authorization on the group**, so new endpoints in a protected area can't be forgotten.
- **`CancellationToken` everywhere**: if a phone loses signal, the server stops wasted work.

---

## 6. Request lifecycle (end-to-end example)

*A provider submits their application for review.*

```mermaid
sequenceDiagram
    autonumber
    participant C as Web app
    participant M as Middleware<br/>(rate limit, auth)
    participant E as Endpoint<br/>(Api)
    participant H as Handler<br/>(Application)
    participant P as VerificationApplication<br/>(Domain)
    participant R as Repository<br/>(Infrastructure)
    participant DB as PostgreSQL

    C->>M: POST /api/v1/providers/me/submit<br/>Access JWT (vk_at cookie on web,<br/>Authorization header on mobile)<br/>X-VK-Client: web
    M->>M: CORS, validate JWT + security stamp,<br/>check "verification.apply" permission, rate limit
    M->>E: Authenticated request
    E->>H: HandleAsync()
    H->>R: GetOpenForUserAsync(currentUser)
    R->>DB: SELECT … WHERE provider.user_id = @UserId AND status IN (open)
    DB-->>R: row
    R-->>H: Application (always the caller's own)
    H->>P: Submit(requirements, now)
    P-->>H: Result.Success (status = Submitted)
    H->>R: UpdateAsync(application)
    R->>DB: UPDATE … (in transaction)
    H->>DB: COMMIT (via IUnitOfWork)
    H-->>E: Result.Success
    E-->>C: 204 No Content
```

If any step fails (invalid status, not owner, incomplete application), the handler returns a `Result` with an error. The endpoint turns it into a `ProblemDetails` response (see [section 8](#8-error-handling)). No exceptions are used for expected failures.

---

## 7. Design patterns used

| Pattern | Where | Why we use it |
|---|---|---|
| **Dependency Inversion / Ports & Adapters** | Application interfaces, Infrastructure implementations | Business code doesn't depend on databases or vendors, so undecided vendors can be added later |
| **Dependency Injection** | `Program.cs`, `AddApplication()`, `AddInfrastructure()` | Connects ports to adapters; makes testing with fakes easy |
| **Command / Query handlers (CQRS-lite)** | `Application/<Feature>/<UseCase>/` | One class per use case: small, focused, easy to find and test |
| **Repository** | `IProviderRepository` → `DapperProviderRepository` | Hides SQL from business code; exposes only the queries needed |
| **Unit of Work** | `IUnitOfWork` → `NpgsqlTransaction` | Several repository writes either all succeed or all roll back |
| **Result pattern** | `Result`, `Result<T>`, `Error` | Expected failures are explicit return values, not hidden exceptions |
| **State machine (in entity)** | `Provider` status transitions | The verification lifecycle can't be bypassed |
| **Value Object** | `PhoneNumber`, `Money`, `GeoLocation` | Validates once on creation; can't hold invalid values |
| **Strategy** | OTP sender, geocoder, file storage | Vendor chosen by configuration without code changes |
| **Options pattern** | `IOptions<OtpOptions>`, `IOptions<StorageOptions>` | Strongly-typed, validated configuration at startup |
| **Factory** | `NpgsqlConnectionFactory` (`NpgsqlDataSource`) | One place controls connection creation and pooling |
| **Decorator** *(when needed)* | e.g. caching around a category query | Adds behaviour without changing the original class |
| **Transactional Outbox** *(future)* | Notifications after state changes | Guarantees "status changed" and "send SMS" never get out of sync |

### Result pattern in detail

```csharp
public sealed record Error(string Code, string Message, ErrorType Type);

public enum ErrorType { Validation, NotFound, Conflict, Forbidden, Unauthorized, Unexpected }

public static class ApplicationErrors
{
    public static readonly Error NotFound =
        new("application.not_found", "Application not found.", ErrorType.NotFound);

    public static readonly Error Incomplete =
        new("application.incomplete", "Complete all required steps before submitting.", ErrorType.Validation);

    public static Error CannotSubmitInStatus(ApplicationStatus status) =>
        new("application.invalid_status", $"An application in status '{status}' cannot be submitted.", ErrorType.Conflict);
}
```

**C# 15 union types (to evaluate):** .NET 11 / C# 15 adds a `union` keyword with compiler-checked exhaustive matching, and ASP.NET Core 11 supports unions in JSON bodies. Handler return types such as `union SubmitResult(Success, Error)` could replace parts of the hand-written `Result` type. Before the backend starts, confirm the feature is stable (not preview) in the shipped .NET 11 SDK and decide whether to adopt it. Until then, the plain `Result` type above is the baseline.

**Exceptions are reserved for the unexpected** (database down, bugs). They're caught by `GlobalExceptionHandler`, logged, and returned as a generic 500 with no internal details.

---

## 8. Error handling

All errors use **RFC 9457 Problem Details** with an extra stable `errorCode`:

```json
{
  "type": "https://vishwakarmakaushal.com/errors/application.invalid_status",
  "title": "Conflict",
  "status": 409,
  "detail": "An application in status 'Approved' cannot be submitted.",
  "errorCode": "application.invalid_status",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

| `ErrorType` | HTTP status |
|---|---|
| Validation | 400 Bad Request (with an `errors` field map) |
| Unauthorized | 401 Unauthorized |
| Forbidden | 403 Forbidden |
| NotFound | 404 Not Found |
| Conflict | 409 Conflict |
| Unexpected | 500 Internal Server Error (no details outside development) |

**Localization:** the API returns a stable `errorCode`. The web and mobile apps translate the code into English or Hindi with their own message files. The API doesn't need to know the user's language for errors.

---

## 9. Authentication and authorization

### 9.1 Phone OTP login

```mermaid
sequenceDiagram
    participant U as User
    participant W as Web / mobile app
    participant A as API
    participant S as SMS vendor (later)

    U->>W: Enter phone number
    W->>A: POST /api/v1/auth/otp/request
    A->>A: Rate-limit by phone + IP<br/>Generate OTP (fixed 010101 for now)<br/>Store HASH + expiry (5 min)
    A-->>S: Send OTP via IOtpSender (no-op for now)
    A-->>W: 202 Accepted
    U->>W: Enter OTP
    W->>A: POST /api/v1/auth/otp/verify
    A->>A: Compare hash, check expiry<br/>Max 5 attempts, then lock
    A-->>W: Access JWT (15 min) + refresh token (30 days)<br/>Web: as httpOnly cookies · Mobile: in the response body
```

OTP rules:
- OTPs are stored **hashed**, are single-use, expire in minutes, and are **never logged**.
- Strict rate limits on OTP request and verify (per phone number and per IP) protect against SMS-cost abuse and brute force.
- A refused request gets Problem Details with `errorCode` `rate_limited` and a `Retry-After` header (seconds). Behind a reverse proxy or load balancer, list it in `ReverseProxy:KnownProxies` (IP addresses) or `ReverseProxy:KnownNetworks` (CIDR) so `X-Forwarded-For` gives the real client address; `UseForwardedHeaders` runs first. Forwarded headers from anyone else are ignored, so clients cannot change their rate-limit partition (only loopback is trusted by default).
- **Current setup (decision 2026-12-05): fixed OTP `010101`, no SMS.** `FixedOtpCodeGenerator` always produces `010101` and `NoOpOtpSender` sends nothing. In fixed mode, verify accepts `010101` directly (decision 2026-12-06): no prior request, no expiry and not single use, so local sign-in never fails with `auth.otp_expired`. With `Generator=Random` the full path applies (hashed challenge, 5-minute expiry, single use, attempt limits), so switching to real SMS or WhatsApp later only changes configuration.
- **Production guard:** with a fixed code, anyone who knows it can sign in as any phone number. The API therefore **refuses to start** when `ASPNETCORE_ENVIRONMENT=Production` and `Otp:Generator=Fixed`. Development and staging work normally.

### 9.2 Tokens (JWT for web and mobile)

Decision 2026-12-05: **both the website and the mobile app use JWT.** One token model, with transport and storage adapted to each client:

| | Website | Mobile app |
|---|---|---|
| Access token (JWT, 15 min) | `httpOnly`, `Secure`, `SameSite=Lax` cookie `vk_at`, `Domain=vishwakarmakaushal.com` | Response body → Expo SecureStore → `Authorization: Bearer` header |
| Refresh token (random, 30 days, rotating) | `httpOnly`, `Secure`, `SameSite=Lax` cookie `vk_rt` | Response body → Expo SecureStore |
| Readable by JavaScript? | **No.** An XSS bug cannot steal either token | n/a |
| How the API receives it | The JWT bearer handler reads `vk_at` from the cookie when there is no `Authorization` header | `Authorization` header |

**Access token (JWT)**
- Signed with **ES256** (ECDSA P-256). The private key comes from the secret store; tokens carry a `kid` so keys can be rotated without logging everyone out.
- Claims: `sub` (user id), `sid` (refresh-token family), `sstamp` (security stamp), `iat`, `exp`, `iss`, `aud`. **No roles or permissions** in the token (9.3).
- Lifetime 15 minutes. Validated with issuer, audience, lifetime and a small clock-skew allowance.

**Refresh token**
- 256-bit random value, stored only as a SHA-256 hash in `refresh_tokens`, 30-day lifetime.
- **Rotated on every use:** `POST /auth/refresh` returns a new access + refresh pair and marks the old refresh token as rotated.
- **Reuse detection:** presenting an already-rotated token revokes the whole family (the login on that device). A **grace period of a few seconds** returns the same new pair, so two parallel requests on a slow network don't log the user out.
- Logout revokes the family. "Log out everywhere" revokes all families and changes the security stamp.

**Instant revocation with the security stamp**
- Every user has `security_stamp`; the access token carries it as `sstamp`.
- On each request, after the signature check, the API compares `sstamp` with the user's current stamp. Blocking a user, changing their roles or "log out everywhere" sets a new stamp, so old tokens stop working **immediately**, not after 15 minutes.
- The lookup is cached per user with `HybridCache` for about a minute, and cleared when the stamp changes, so most requests never touch the database.

**Website specifics**
- **CSRF:** cookies are sent automatically, so state-changing requests must carry the `X-VK-Client: web` header (forcing a CORS preflight). CORS allows credentials only from the web origins. `SameSite=Lax` adds a second layer.
- **Server rendering:** the Next.js server forwards the `vk_at` cookie to the API as an `Authorization: Bearer` header.
- **Expired access token:** the browser client calls `POST /auth/refresh` once and retries. For server-rendered pages, `proxy.ts` refreshes **before rendering** when `vk_at` has expired but `vk_rt` is present, and sets the new cookies on the response. See `web-architecture.md` §9.

### 9.3 Authorization: permissions, not role names

| Layer | Question | Mechanism |
|---|---|---|
| **Api (permission policies)** | *May this user perform this kind of action at all?* | `RequireAuthorization(Permissions.VerificationReview)` on endpoint groups or endpoints |
| **Application (rules and ownership)** | *May this user touch **this specific** record, in its current state?* | Handler checks ownership and state (e.g. provider is approved before quoting) |

- Roles are data in `roles`; permissions are constants in the Application layer (`Permissions.VerificationReview = "verification.review"`) and rows in `permissions`. The API **never** checks a role name.
- On each request the user's permissions are resolved from `user_roles → role_permissions`, using the same per-user cache as the security stamp. They are not stored in the token, which keeps it small and makes role changes apply immediately.
- A permission policy is registered automatically for every constant in `Permissions`, so a new permission needs one constant and one migration row.
- Adding a role such as `verifier` (samaj coordinators who review applications) is an insert of the role and its permissions, with no code change. See `database-design.md` §4.1.

---

## 10. Data access and database

### 10.1 Why Dapper (and not EF Core)

- SQL is written explicitly. That suits PostGIS distance queries and Postgres-specific features.
- It's fast, there's no hidden lazy loading, and the queries are easy to reason about.
- The trade-off: more hand-written SQL. Repositories keep it organised in one place per aggregate.

### 10.2 Conventions

| Topic | Convention |
|---|---|
| IDs | `uuid`, generated in code as **UUID v7** (`Guid.CreateVersion7()`): time-ordered, index-friendly, not guessable like sequential integers |
| Naming | `snake_case` tables and columns, plural table names (`providers`, `service_categories`) |
| Time | `timestamptz`, always UTC; every table has `created_at` and `updated_at` |
| Money | `bigint` **paise** (₹1 = 100). Never floating point |
| Enums | stored as `text` with a `CHECK` constraint. Readable and easy to extend |
| Location | PostGIS `geography(Point, 4326)` with a GiST index |
| Deletion | soft delete (`deleted_at`) for user-facing records; verification documents are never deleted |
| Concurrency | `version` column for optimistic concurrency on records edited by several people (e.g. admin review) |
| SQL safety | parameters only (`@ProviderId`). String-built SQL is never allowed |

### 10.3 Example: "find approved electricians within 10 km"

```sql
SELECT p.id, u.display_name, p.experience_years,
       ST_Distance(p.location, @Point) AS distance_m
FROM providers p
JOIN users u ON u.id = p.user_id
WHERE p.status = 'approved'
  AND ST_DWithin(p.location, @Point, @RadiusMeters)
  AND EXISTS (SELECT 1 FROM provider_services ps
              WHERE ps.provider_id = p.id AND ps.category_id = @CategoryId)
ORDER BY distance_m
LIMIT @PageSize;
```

`EXISTS` (instead of a `JOIN`) returns each provider once even if they list several services in the category.

Indexes that keep it fast as providers grow:

```sql
-- only approved providers are ever searched, so the spatial index covers just those
CREATE INDEX ix_providers_location_approved ON providers USING gist (location) WHERE status = 'approved';
CREATE INDEX ix_provider_services_category ON provider_services (category_id, provider_id);
```

**Index rule:** every foreign key and every column used in a frequent `WHERE` or `ORDER BY` gets an index, added in the same migration as the query that needs it. Slow queries are found with `pg_stat_statements` and checked with `EXPLAIN ANALYZE`.

### 10.4 Migrations (FluentMigrator, run automatically at startup)

Decision 2026-12-05: migrations use **FluentMigrator** and run **automatically when the API starts**.

**SQL stays the source of truth.** The reviewed `.sql` files in `backend/database/migrations/` are embedded into the Infrastructure assembly. Each FluentMigrator class only runs its file:

```csharp
[Migration(2026120501, "Identity: users, roles, permissions, OTP, refresh tokens, consents")]
public sealed class M0002_Identity : ForwardOnlyMigration
{
    public override void Up() => Execute.EmbeddedScript("0002_identity.sql");
}
```

- **Version numbers** are `yyyyMMddNN` (date + sequence). Two developers creating migrations on the same day pick different `NN`; the number order is the run order.
- **Forward-only.** Rolling back a live database is done with a new forward migration, never with `Down()`.
- Migrations that cannot run inside a transaction (e.g. `CREATE INDEX CONCURRENTLY`) use `[Migration(…, TransactionBehavior.None)]` and contain only that statement.
- Applied migrations are recorded in **`public.schema_migrations`** (custom `IVersionTableMetaData`, lowercase snake_case to match the rest of the schema).
- **Never edit a migration that has been applied.** Add a new one.

**What happens at startup**

```mermaid
sequenceDiagram
    participant A as API instance
    participant DB as PostgreSQL

    A->>DB: connect as vk_migrator
    A->>DB: pg_advisory_lock(migrations)
    Note over A,DB: other instances wait here
    A->>DB: read schema_migrations
    A->>DB: apply pending migrations (each in its own transaction)
    A->>DB: pg_advisory_unlock
    A->>A: start accepting requests (runtime queries as vk_app)
```

| Rule | Why |
|---|---|
| **Advisory lock** around the run | With several instances starting together, exactly one migrates; the rest wait and then find nothing to do |
| **One connection string by default** (decision 2026-12-05): migrations use `ConnectionStrings:Database` unless `ConnectionStrings:Migrations` is set. Production can set a separate schema-owner account there (`database/setup/roles.psql`) | Simple locally; least privilege remains available for production |
| **Fail fast**: if a migration fails, the API logs the error and **stops** | It never serves traffic against a half-migrated database; the hosting platform restarts it after the fix |
| **Startup timeout** (configurable, e.g. 5 min) on the lock wait | A stuck lock surfaces as a clear startup failure instead of a hang |
| `Database:MigrateOnStartup` (default `true`) | Can be switched off for special cases (e.g. a one-off maintenance run with `--migrate-only`) |
| Expand-then-contract for changes to live data (database-design §17) | New code must work with both the old and new schema while instances roll over |

### 10.5 Schema

The full schema (every table, constraint, index, lifecycle, retention rule and the migration order) is in [`database-design.md`](./database-design.md). All tables live in the default `public` schema (decision 2026-12-05); modules are a grouping in code and docs only.

---

## 11. Private documents and file storage

Identity and verification documents are the most sensitive data in the system.

```mermaid
sequenceDiagram
    participant W as Web app
    participant A as API
    participant S as S3 (private bucket)

    W->>A: POST /providers/me/documents/upload-url<br/>{ type, contentType, size }
    A->>A: Check owner, allowed type/size
    A-->>W: Presigned PUT URL (expires in 5 min) + documentId
    W->>S: PUT file directly to S3
    W->>A: POST /providers/me/documents/{id}/confirm
    A->>S: Verify object exists, size, type
    A->>A: Mark document uploaded

    Note over A,S: Admin viewing
    A->>A: Admin policy + audit log entry
    A-->>W: Presigned GET URL (expires in 2 min)
```

Rules:
- The bucket is **private** with **Block Public Access** on. No object ever has a public URL.
- Files go **directly** between the browser and S3 using short-lived presigned URLs, so large uploads don't pass through the API server.
- Storage keys are random (`documents/{uuid}`). Names and phone numbers never appear in keys.
- Server-side encryption is enabled. Allowed types are images and PDF, with a size limit.
- **Every admin view of a document is written to `audit_log`.**
- Aadhaar: the **full Aadhaar card is required** as identity evidence (decision 2026-12-05); all other evidence is optional. Full Aadhaar files get a dedicated KMS key, 2-minute inline-only view URLs, an audit row per view, and explicit consent. They are never deleted (decision 2026-12-09). See [`database-design.md` §14.1](./database-design.md#141-full-aadhaar-card-extra-protection-and-legal-review). **Legal review is required before launch.**
- *Future:* malware scanning of uploads before they're marked as uploaded.

---

## 12. API conventions

| Topic | Convention |
|---|---|
| Base path | `/api/v1/…`. A breaking change means `/api/v2` |
| Style | REST resources, plural nouns: `/providers`, `/service-categories` |
| "Me" routes | `/providers/me/…` for the caller's own data, so clients never send their own id |
| Route ids | typed route constraints (`/providers/{id:guid}`), so `/providers/me` and `/providers/{id}` never clash and bad ids fail fast with 404 |
| Response size | list endpoints return **summary** shapes (only what a card shows); full detail only on the detail endpoint. Responses are compressed (Brotli/gzip) |
| Actions | state transitions as sub-resources: `POST /admin/providers/{id}/approve` |
| JSON | `camelCase`, enums as strings (`"underReview"`), `null` fields omitted |
| Dates | ISO 8601 UTC: `2026-12-05T10:30:00Z` |
| Money | integer paise: `{ "amountPaise": 25000, "currency": "INR" }` |
| Pagination | Every list takes `?page=&pageSize=`, response `{ items, page, pageSize, totalCount }`. Missing values come from the `PaginationPolicy` appsettings section (`DefaultPage` 1, `DefaultPageSize` 10, `MaxPageSize` 50; validated at startup); a larger `pageSize` is cut to the maximum. Endpoints build the page with `PaginationPolicy.Request(page, pageSize)`, never a hardcoded size. The web loads further pages as the user scrolls. Admin lists, the customer's and professional's own bookings, the user's own feedback and public professional search also take `search` (trimmed, max 100; LIKE wildcards taken literally; phone search also matches the digits typed with spaces) and `sort` + `dir` (`asc`/`desc`): each list has a `SortSpec` in `ListSorts` naming its sortable fields, unknown fields are ignored, and the repository maps each field to a fixed column through `SqlSort.OrderBy` (never user text in SQL), with the id as tie breaker so pages never overlap. A professional's public reviews take only `sort`. Own bookings never search phone numbers (they are only shared after confirmation). Notifications have neither: their text is built by the client from the type and data. Search may move to cursor pagination later |
| Filtering | query parameters: `?categoryId=…&lat=…&lng=…&radiusKm=10` |
| Errors | Problem Details + `errorCode` ([section 8](#8-error-handling)) |
| Idempotency | `Idempotency-Key` header on "create" calls that matter (e.g. bookings, payments) so a retry on a flaky network doesn't create duplicates |
| Documentation | OpenAPI document at `/openapi/v1.json`; the web app can generate typed clients from it |

---

## 13. Modules and endpoint map

Features are grouped into modules. Each module is a folder in every layer (`Domain/Providers`, `Application/Providers`, `Api/Endpoints/ProviderEndpoints.cs`).

All modules below are in scope for the current build (decision 2026-12-05). Only the last rows are deferred.

| Module | Example endpoints |
|---|---|
| **Auth** | `POST /auth/otp/request`, `POST /auth/otp/verify`, `POST /auth/refresh`, `POST /auth/logout`, `POST /auth/logout-all` |
| **Users** | `GET /me`, `PATCH /me` (name, language), `GET/POST/PUT/DELETE /me/addresses` |
| **Catalog** | `GET /categories?regionId&audience`, `GET /regions` (public); admin category management; `GET/PUT /admin/regions/cities/{id}/services` (which services a city offers) |
| **Provider onboarding** | `GET/PUT /providers/me`, `PUT /providers/me/services`, work photos, `GET/PUT /providers/me/application` (community details), document upload-url/confirm, `POST /providers/me/application/submit` |
| **Admin verification** | `GET /admin/applications?status=submitted`, `GET /admin/applications/{id}`, `POST …/approve`, `…/reject`, `…/request-changes`, `GET …/documents/{docId}/view-url`, `POST /admin/providers/{id}/suspend` |
| **Profile photo** | `PUT/DELETE /me/provider/photo` (multipart; shrunk to 800 px JPEG by the website), `GET /providers/{id}/photo` (public once approved, cache key `?v=photoId`; before approval only the provider and reviewers), `DELETE /admin/providers/{id}/photo` (`providers.manage`; audited, provider notified) |
| **Discovery** | `GET /providers?categoryId&lat&lng` (public, approved only), `GET /providers/{id}/profile` (public page: profile, services and prices, published portfolio; no phone or address), `GET /providers/{id}/reviews` |
| **Portfolio** | `GET/POST /me/provider/portfolio`, `PUT/DELETE /me/provider/portfolio/{projectId}`, `POST /me/provider/portfolio/{projectId}/photos` (multipart; metadata such as GPS removed), `DELETE …/photos/{fileId}`; `GET /providers/{id}/portfolio/{fileId}` (public for published projects of approved professionals, otherwise owner and admins); `GET /admin/providers/{id}/portfolio` (`users.view`), `POST /admin/portfolio/{projectId}/hide` and `…/restore` (`providers.manage`; audited, professional notified). Limits: 20 projects, 6 photos each |
| **Service requests & quotations** | `POST /service-requests`, `GET /service-requests/mine`, `GET /provider/requests` (open near me), `POST /service-requests/{id}/quotations`, `POST /quotations/{id}/accept` |
| **Bookings** | `POST /bookings` (direct), `GET /bookings/mine`, `POST /bookings/{id}/confirm`, `…/decline`, `…/start`, `…/complete`, `…/cancel` |
| **Reviews & complaints** | `POST /bookings/{id}/review`, `POST /bookings/{id}/complaints`, admin review hiding and complaint handling |
| **Feedback about the platform** | `POST /me/feedback` (feedback, suggestion or complaint; `feedback.create`; at most `feedback.daily_limit` per 24 hours), `GET /me/feedback` (with answers); `GET /admin/feedback?status&kind`, `POST /admin/feedback/{id}/respond` (status + optional answer; `feedback.manage`; audited, sender notified) |
| **Commission** | `GET /me/provider/commission` (balance, overdue, next due, block, rule, how to pay), `GET /me/provider/commission/entries`; `GET /admin/commission?filter` (owed, overdue, blocked, credit), `GET /admin/commission/totals`, `GET /admin/commission/months`, `GET /admin/providers/{id}/commission`, `GET …/commission/entries` (`commission.view`); `POST …/commission/payments`, `…/payouts`, `…/corrections` (waiver, adjustment, reversal; `commission.manage`; audited, professional notified, block checked again at once). Charged at completion; an hourly job sends the reminder and sets or lifts the block (`docs/architecture/commission.md`) |
| **Notifications** | `GET /me/notifications`, `POST /me/notifications/{id}/read` (in-app only) |
| **Announcements** | `GET /announcements?surface&regionId` (public); `GET/POST/PUT /admin/announcements` |
| **Referrals** | `GET /me/referral`; `GET /admin/referral-rules`, `PUT /admin/referral-rules/{referrerType}/{referredType}`, `GET /admin/referrals`, `GET /admin/referrals/summary`, `POST /admin/referrals/{id}/cancel`, `POST /admin/referral-rewards/{id}/settle` |
| **Complaints** | `POST /bookings/{bookingId}/complaints`, `GET /bookings/{bookingId}/complaints` (the booking's customer, `marketplace.complaint.create`); `GET /admin/complaints` (status), `POST /admin/complaints/{id}/respond` (in_review, resolved or rejected with note; customer notified `complaint.updated`; audited), `marketplace.complaint.manage` |
| **Admin bookings** | `GET /admin/bookings` (view: `current` = in progress or open and due today/overdue, `upcoming` = open for a later day, `past` = closed, sorted by schedule, or none = all, newest first; each item has `overdue`; status; search: code, phone digits or name), `GET /admin/bookings/counts` (current, upcoming, past, overdue; India's date), `GET /admin/bookings/{id}` (both contacts, full address, status history; never the completion code), `GET /admin/bookings/{id}/photos/{fileId}`, `POST /admin/bookings/{id}/cancel` (reason 5-500; both sides notified with `booking.cancelled_by_admin`; audited `booking.cancelled`), all with `marketplace.booking.manage` |
| **Offers** | `GET/POST /admin/offers`, `PUT /admin/offers/{id}` (welcome offers; a new booking keeps the best usable one, discount set at completion) |
| **Promotions** | `POST /promo-links/{code}/scan` (public); `GET/POST /admin/promo-links`, `PUT /admin/promo-links/{id}`, `GET /admin/promo-links/{id}/scans` |
| *Deferred:* SMS/WhatsApp/push, chat | *later* |
| *Deferred:* Payments / subscriptions | *gateway and pricing not decided* |

Public discovery endpoints **only ever return approved providers**, and only public profile fields. Community details and documents are never part of a public response.

---

## 14. Cross-cutting concerns

| Concern | Approach |
|---|---|
| **Validation** | Built-in Minimal API validation (`AddValidation()`) for request shape; domain methods for business rules |
| **Logging** | `ILogger` structured logging; OTPs, tokens, document contents, and full Aadhaar/phone numbers are never logged (phones masked: `98******10`) |
| **Observability** | OpenTelemetry traces and metrics (exporter chosen with hosting); `traceId` returned in every error |
| **Rate limiting** | Built-in rate limiter: strict on OTP endpoints, moderate on public search, standard elsewhere |
| **CORS** | Only the known web origins (`vishwakarmakaushal.com`, local dev), with credentials allowed for those origins only |
| **Security headers** | HSTS, `X-Content-Type-Options`, no server banner |
| **Health checks** | `/health` (liveness) and `/health/ready` (database connection + migration status). See [14.2](#142-health-checks) |
| **Time** | `TimeProvider` injected via `IClock`; never `DateTime.Now` |
| **Caching** | `HybridCache` for rarely-changing data (service categories). Nothing user-specific is cached at first |
| **Audit** | Every admin action (approve, reject, document view, suspend) is written to `audit_log` |
| **Background work** | `BookingExpiryJob` expires unanswered booking requests every minute (rows locked with `SKIP LOCKED`, safe on several instances). A hosted `BackgroundService` removes expired OTPs and refresh tokens and, later, dispatches the outbox. Slow work (SMS, push, image processing) never runs inside the HTTP request |
| **Compression** | Response compression (Brotli, gzip) for JSON, which matters on slow mobile networks |

### 14.2 Health checks

| Endpoint | Checks | Healthy when | Used by |
|---|---|---|---|
| `GET /health` | Nothing external | The process is running | Liveness probe: restart the container if this fails |
| `GET /health/ready` | **`database`**: opens a connection as `vk_app` and runs `SELECT 1` (2-second timeout). **`migrations`**: compares the migrations in the build with `schema_migrations` | Database reachable **and** no pending migrations | Readiness probe / load balancer: send traffic only when ready; also for people checking the system |

Example `/health/ready` response:

```json
{
  "status": "Healthy",
  "totalDurationMs": 18,
  "checks": {
    "database":   { "status": "Healthy", "durationMs": 6 },
    "migrations": { "status": "Healthy", "durationMs": 9,
                    "data": { "applied": 12, "pending": 0, "latest": 2026120512 } }
  }
}
```

- Returns **200** when healthy and **503** when any check is unhealthy (e.g. `"database": "Unhealthy"`, or `"migrations": { "pending": 2 }`).
- **No secrets or internals in the response:** no connection strings, host names or exception messages outside Development. Errors go to the logs with the `traceId`.
- Health endpoints are excluded from rate limiting and from request logging, so probes don't flood the logs.
- The migration check reads `schema_migrations` once and caches the result for a few seconds, so frequent probes stay cheap.

### 14.1 Scaling out

The API is designed so more instances can be added behind a load balancer without code changes:

| Concern | What makes it scale |
|---|---|
| **Stateless instances** | No in-memory user state. Access tokens are self-contained JWTs, refresh tokens live in PostgreSQL, and files live in S3 |
| **Signing keys** | All instances load the same JWT signing keys from the secret store (with `kid` for rotation), so a token issued by one instance is valid on all of them |
| **Security stamp and permissions** | Cached per user with `HybridCache` (about one minute); cleared when roles or the stamp change. With several instances, the Redis second level keeps the caches consistent |
| **Caching** | `HybridCache` in memory at first; add a Redis second level when running more than one instance |
| **Rate limiting** | The built-in limiter counts per instance. With several instances, enforce the strict OTP limits in the database or Redis (or at the load balancer/WAF), so limits can't be multiplied by the number of servers |
| **Database connections** | One `NpgsqlDataSource` per instance with a bounded pool. If instances multiply, add PgBouncer in front of PostgreSQL |
| **Database load** | Indexes per [section 10.3](#103-example-find-approved-electricians-within-10-km); public reads cached at the web tier; a read replica only if measurements show it is needed |
| **Background jobs** | Jobs that must run once (e.g. outbox) take a PostgreSQL advisory lock, so only one instance runs them at a time |

---

## 15. Testing strategy

| Test type | Project | What it covers | Speed |
|---|---|---|---|
| **Domain unit tests** | `Domain.Tests` | State machine, value objects, business rules | Milliseconds, no I/O |
| **Application unit tests** | `Application.Tests` | Handlers with fake repositories: ownership checks, error paths | Milliseconds |
| **Integration tests** | `IntegrationTests` | Real HTTP pipeline (`WebApplicationFactory`) against **real PostgreSQL + PostGIS** (the local test database): SQL, migrations, auth, Problem Details | Seconds |
| **Architecture tests** | `ArchitectureTests` | Dependency rule: Domain references nothing; Application doesn't reference Infrastructure, Dapper, or ASP.NET Core | Milliseconds |

Priorities: every provider status transition, every authorization rule (especially "user A cannot see user B's documents"), and every PostGIS query gets a test.

Tooling: xUnit v3 for all test projects. **No Docker** (decision 2026-12-05): integration tests use a dedicated local database, `vishwakarma_kaushal_test`, which the API creates on first test run (override with the `VK_TEST_DATABASE` environment variable). Every run drops that database (its name must end with `_test`), creates it again and applies all migrations from zero, so tests never touch the development database. One API serves the whole run (`ApiFactory`); each test makes its own people with new phone numbers through the API (`World`), so tests need no clean-up. A test that changes a setting puts it back, and time moves forward only through `TestClock`. `AccessRulesTests` calls every endpoint the API has, so a new endpoint without a permission fails a test. In CI, the same tests run against a PostgreSQL service with PostGIS installed.

---

## 16. Configuration and environments

| Environment | Purpose | Notes |
|---|---|---|
| **Development** | Local machine | PostgreSQL 18 + PostGIS 3.7 installed on Windows (no Docker); connection string in `appsettings.Development.json`; the API creates the database if missing, fixed OTP `010101`, local S3-compatible storage or a dev bucket, user secrets |
| **Staging** | Pre-release testing | Fixed OTP until an SMS vendor exists, fake data only |
| **Production** | Live | Real vendors, secrets from the hosting platform's secret store |

- Configuration sources: `appsettings.json` → `appsettings.{Environment}.json` → environment variables → user secrets (development only).
- Every options class is **validated at startup** (`ValidateOnStart()`), so a missing setting fails immediately rather than on the first request.
- Vendor choice is configuration, e.g. `"Otp": { "Generator": "Fixed", "FixedCode": "010101", "Sender": "None" }` today; later `"Generator": "Random", "Sender": "<vendor>"`.
- No secrets in git. The repository holds only placeholder values.
- **Runtime business settings** (joining fee, welcome kit, limits, support contact) are not configuration: admins change
  them in the database (`app_settings`, see database-design.md §11.1). Code reads them through `IAppSettings`
  (typed getters, HybridCache for 1 minute, cleared on save). `GET /api/v1/settings` returns the public ones; the web
  caches them with `"use cache"` + tag `app-settings`, cleared by a Server Action after an admin saves. The API
  enforces settings; the UI only displays them.

---

## 17. Open decisions

These are intentionally **not** decided. The architecture leaves room for each one.

| Decision | Where it plugs in |
|---|---|
| Provider verification policy and required evidence | Configuration + Application validation; `community_details` fields |
| OTP / SMS / WhatsApp vendor (requires DLT registration in India); fixed code `010101` until then | `IOtpCodeGenerator` + `IOtpSender` adapters |
| Maps / geocoding vendor | `IGeocoder` adapter |
| Payment gateway, commission, subscriptions | New Payments module (when decided) |
| Cancellation and refund policy | Bookings module configuration |
| Launch geography | Configuration / data, not code |
| Hosting platform (AWS service, containers, region) | Infrastructure + deployment docs |
| Notification channels (SMS, WhatsApp, push) | `INotificationSender` strategies |

When a decision is made, record it as an ADR in `docs/architecture/decisions/` and update this document.

---

## 18. Standards this design follows

| Area | Standard / reference |
|---|---|
| Architecture | Clean Architecture (Robert C. Martin), Ports & Adapters (Alistair Cockburn), with vertical-slice feature folders |
| API security | OWASP API Security Top 10 (2023). Ownership checks address API1 "Broken Object Level Authorization" |
| Error responses | RFC 9457 Problem Details for HTTP APIs |
| Token handling | OAuth 2.0 Security Best Current Practice (RFC 9700): short-lived access tokens, rotating refresh tokens with reuse detection |
| Identifiers | RFC 9562 UUID version 7 |
| Dates | ISO 8601 / RFC 3339, UTC |
| API description | OpenAPI, generated by `Microsoft.AspNetCore.OpenApi` |
| Data protection | India's Digital Personal Data Protection Act 2023 (consent, purpose limitation, retention), UIDAI guidance on Aadhaar (full-card storage pending legal review) |
| .NET practice | Microsoft's ASP.NET Core Minimal API guidance: `MapGroup`, `TypedResults`, built-in validation, `IExceptionHandler`, Options validation, `TimeProvider` |
