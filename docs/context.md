# Project Context (sessions 1–5, 2026-11-18 to 2026-12-05)

Condensed input for future sessions. It replaces the earlier per-session summaries, which have been deleted. Where an earlier decision was later reversed, only the current decision is recorded here. Update this file at the end of each session.

---

## 1. Working agreement

- The main goal is **learning**. Claude is a **guide**: it explains concepts and reasoning, gives hints and small examples, and reviews attempts. **Mauricio writes the code.**
- Claude changes files directly **only when explicitly asked**, and commits only when asked (a deletion request is not a commit request). That usually means repetitive or mechanical work: docs, ADRs, renames, project files, commits and pushes, summaries. When asked to "review", Claude reviews and does not edit code.
- **Workflow:** write a piece, ask for a review, fix, and repeat until the build, `dotnet format --verify-no-changes`, and `dotnet test` are all clean. Then commit, with Claude doing it when asked.
- **Reviews should:**
  - name the file and line;
  - explain *why*, not just what;
  - check whether each test would still pass if the code were wrong;
  - suggest temporarily breaking the code to see a test fail.
- **Commits:** small and focused, on `main`, pushed, with the result of the GitHub Actions run checked (`gh run watch`). The commit message ends with the `Co-Authored-By` line given by the harness.
- Never repeat real credentials in docs or summaries. The old hardcoded values are still in git history.

## 2. Project

- A portfolio **Property Management API** for one residential building: units, tenants, leases, move-outs, rent charges and payments, and maintenance tickets with a full event timeline.
- **Stack:** .NET 10 (SDK pinned to `10.0.402`), ASP.NET Core, EF Core with PostgreSQL 18.7, and a minimal Blazor WebAssembly frontend. xUnit for tests, NetArchTest for architecture tests, Testcontainers planned.
- **Key docs:**
  - `docs/Design.md`: entities, ER diagrams (the only source for them), workflows, permission matrix, business rules, the **decision log (section 8)**, and future improvements (section 9);
  - `docs/Plan.md`: milestones and layout;
  - `docs/adr/`: ADRs;
  - `docs/context.md`: this file;
- **Milestones:**
  - M0 foundations (done);
  - **M1 identity and accounts (weeks 2–4, in progress)**;
  - M2 building structure;
  - M3 leasing;
  - M4 maintenance tickets;
  - M5 financial milestone;
  - M6 hardening and release.

## 3. Repository layout (current)

```
.gitattributes              (* text=auto eol=lf)
.editorconfig               (repo root, root = true)
.github/workflows/ci.yml
.vscode/settings.json       (files.insertFinalNewline)
docs/  Design.md, Plan.md, context.md,
       adr/0001-clean-architecture-with-enforced-layers.md,
       adr/0002-user-credentials-in-domain.md
README.md
PropertyManagement/
  PropertyManagement.slnx   (solution folders /Backend/, /Tests/, /Tests/Integration/, /Tests/Unit/)
  Directory.Build.props     (net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors)
  Directory.Packages.props  (central package versions)
  global.json  docker-compose.yml  .env.example  (.env is git-ignored)
  Backend/{Domain,Application,Infrastructure,Api}/<Layer>.csproj
  Tests/Architecture/ArchitectureTests.csproj
  Tests/Unit/{Domain,Application}/<Layer>Tests.csproj
  Tests/Integration/{Api,Infrastructure}/<Layer>Tests.csproj
  Frontend/                 (empty, added in M1)
```

- **Naming rule: namespace = folder path.** Every `.csproj` sets `AssemblyName` and `RootNamespace` explicitly:
  - `PropertyManagement.Backend.<Layer>`;
  - `PropertyManagement.Tests.Unit.<Layer>` and `PropertyManagement.Tests.Integration.<Layer>`;
  - `PropertyManagement.Tests.Architecture`.
- Test projects are named `<Layer>Tests.csproj` because a solution folder can't hold two projects with the same name. The test projects reference `..\..\..\Backend\...`; the Architecture project references `..\..\Backend\...`.
- Domain code is in `PropertyManagement.Backend.Domain` (`Entity`) and `PropertyManagement.Backend.Domain.Users`. Tests are in `PropertyManagement.Tests.Unit.Domain.Users`.
- **Dependencies point inward only:**
  - Application → Domain;
  - Infrastructure → Application and Domain;
  - Api → Application and Infrastructure.

## 4. Tooling, CI, environment

- **CI** (`ci.yml`) runs on push to `main` and on PRs, on `ubuntu-latest`, with `actions/checkout@v5` and `actions/setup-dotnet@v5`. `global-json-file: PropertyManagement/global.json` makes it install exactly `10.0.402`, because `setup-dotnet` ignores `rollForward`. The steps, run in `PropertyManagement/`, are restore, `format --verify-no-changes`, `build --no-restore` and `test --no-build`. Every push so far has passed.
- **Code style** (`.editorconfig`):
  - LF line endings, 2-space indent, file-scoped namespaces;
  - explicit types unless the type is obvious;
  - `_camelCase` private fields, including `private const` in tests;
  - `I` prefix for interfaces, `T` prefix for type parameters;
  - all as warnings, and warnings are errors.

  Trailing whitespace and a missing final newline are the most frequent format failures; `dotnet format` fixes both.
- **Line endings:** the root `.gitattributes` enforces LF when files are staged. It was added after CRLF kept coming back (`git add --renormalize .` fixed `ci.yml`).
- **Docker on macOS:**
  - **Colima** provides the Docker daemon. Run `colima start` after a reboot.
  - Compose runs from `PropertyManagement/`. Postgres 18 needs the volume mounted at `/var/lib/postgresql`, not `.../data`.
  - Credentials come from `.env` (`POSTGRES_PASSWORD` is required, via `:?`). They're applied only when an empty volume is first initialised; `down -v` deletes the data.
  - The README has the setup steps: `cd PropertyManagement`, `cp .env.example .env`, `docker compose up -d`.
- **Testcontainers + Colima:** `~/.testcontainers.properties` (user-level, not in the repo) sets `docker.host` to Colima's socket (`unix:///Users/mauricio/.colima/default/docker.sock`) and `docker.socket.override=/var/run/docker.sock` for Ryuk. It's untested until the first Testcontainers test runs. CI needs no such settings.
- **macOS trap:** the file system ignores letter case and `core.ignorecase=true`, so Git doesn't see case-only renames. Use a two-step `git mv a tmp && git mv tmp A`. Otherwise the Linux CI breaks.
- **Restructuring tips:**
  - delete `bin/` and `obj/` after moving projects;
  - "Developer: Reload Window" if VS Code recreates old folders;
  - after any namespace change, update the architecture test constants and re-run the break-a-rule experiment.

## 5. Architecture tests (`Tests/Architecture/LayerDependencyTests.cs`)

- Four NetArchTest rules:
  - Domain does not depend on Application, Infrastructure or Api;
  - Domain does not depend on `Microsoft.EntityFrameworkCore`;
  - Application does not depend on Infrastructure or Api;
  - Infrastructure does not depend on Api.
- Namespace constants such as `"PropertyManagement.Backend.Application"`. Each assembly is located with `typeof(Backend.<Layer>.AssemblyReference).Assembly`. Failure messages list `FailingTypeNames`.
- **NetArchTest matches namespace text by prefix.** A stale constant makes a rule match nothing, and it passes silently. This happened during the session 5 rename and was caught only by the experiment.
- **Experiment to repeat after any restructure:** add a type in Domain that uses a type from `PropertyManagement.Backend.Infrastructure.Fake`. `Domain_ShouldNotDependOn_OtherLayers` must fail. Then delete the temporary files.
- **Known limits:**
  - an outward project reference is already blocked by MSBuild (circular dependency);
  - an unused package reference isn't detected;
  - `[Key]` (DataAnnotations) isn't caught by the EF Core rule.

## 6. Domain model so far (`Backend/Domain/`)

| Type | Summary |
| --- | --- |
| `Entity` | Abstract. `public Guid Id { get; }`, set in a protected constructor with `Guid.CreateVersion7()`. Only the `User` hierarchy inherits it. Equality by Id is deferred. |
| `User` | Abstract partial. `FirstName`, `LastName`, `DateOfBirth` (`DateOnly`, strictly before today in UTC), `PhoneNumber`, `Email` (trimmed and checked against `^[^@\s]+@[^@\s]+\.[^@\s]+$`), `IsActive` (default `true`), `CreatedAt`/`UpdatedAt` (`DateTimeOffset`, set **only** by a future `SaveChanges` interceptor). Methods: `UpdatePersonalInfo(...)`, `UpdateEmail(email)`, `Activate()`, `Deactivate()`. The protected constructor calls these, so each rule exists once. A protected parameterless constructor exists for EF Core. |
| `UserCredential` | Not an `Entity`. `UserId` is both PK and FK. Holds `PasswordHash` (`= null!` initializer), `FailedAttempts`, `LockoutEnd?`, `LastLogin?`. Constants `MaxFailedAttempts = 3`, `LockoutDuration = 2h`. `RecordFailedLogin(now)` does nothing during a lock; at 3 failures it locks and resets the counter. `RecordSuccessfulLogin(now)` throws `InvalidOperationException` while locked, otherwise it resets the counter and sets `LastLogin`. `ResetPasswordHash(hash)` clears the counter and lock and keeps `LastLogin`. `IsLockedOut(now) => LockoutEnd > now`. Private constructor for EF Core. Uses the C# 14 `field` keyword in its validating setters. |
| `EmergencyContact` | `sealed record` value object. `Name` and `PhoneNumber` are get-only, validated, then trimmed. Constructor `(name, phoneNumber)`, plus a private one for EF Core (`= null!` initializers). |
| `Tenant` | `sealed`, derives from `User`. `EmergencyContact? EmergencyContact { get; private set; }`. Constructor: the five `User` parameters plus `EmergencyContact? emergencyContact = null`, passed on with `: base(...)`. `UpdateEmergencyContact(contact)` rejects null with `ArgumentNullException.ThrowIfNull`; `RemoveEmergencyContact()` clears it. **No status property.** |
| `Admin` | `sealed`, derives from `User`, no data of its own. A public constructor with `: base(...)` and a private one for EF Core. |

**Tests** (`Tests/Unit/Domain/Users/`): `UserTests` (with a `file sealed class TestUser`), `UserCredentialTests` (fixed clock 2026-01-01 10:00 UTC), `EmergencyContactTests`, `TenantTests` and `AdminTests`. **77 domain and 4 architecture tests pass.**

## 7. Domain and testing conventions (also in Design.md section 8)

- **Private setters.** State changes go through methods named after the business action. Setters only store, with validation at most; rules go in methods.
- **Invalid input** throws `ArgumentException` (`ThrowIfNullOrWhiteSpace`, `ThrowIfNull`). **A call that's invalid in the current state** throws `InvalidOperationException`. Never use `ApplicationException`.
- **Null checks come before `.Trim()`,** and the trimmed value is what gets stored.
- **EF Core constructors:** every entity or value object has a non-public parameterless constructor with the comment `// Used by EF Core when loading from the database.`. It's `private` in sealed classes and `protected` in abstract ones. Non-nullable reference properties get `= null!`. A property initializer writes the backing field directly and **doesn't call the setter**, so no validation runs on load.
- **`= null!` vs `?`:** use `= null!` for a property EF Core will fill in. Use `?` only when null is a real, meaningful state. A nullable parameter takes `= null`, never `= null!`.
- **Non-nullable parameters** are a compile-time hint only, so public methods still guard against null.
- **Subtype constructors must call `: base(...)`.** Without it, C# silently calls the protected parameterless constructor and skips all validation. This was a real bug in the first version of `Tenant`.
- **Time:** the domain never reads the clock. Time-dependent methods take `DateTimeOffset now`, and Application supplies it from `TimeProvider`. `DateOnly` for dates, `DateTimeOffset` in UTC for timestamps. Postgres has no unsigned types, so use `int`.
- **Value objects** are `sealed record`s with explicit constructors, not positional ones, and get-only properties, not `init`, because a `with` expression skips the constructor's validation. They normalise values before storing them.
- **Tests:**
  - named `Method_Scenario_ExpectedResult`;
  - each test class has one factory with optional parameters and valid defaults. `DateOnly?`/`Guid?` defaults with `??`, because default values must be compile-time constants, and `static readonly` for non-constant values;
  - `[Theory]` with `null`, `""`, `"   "` for blank-string checks;
  - `Assert.Throws` for an exact type, `ThrowsAny` only when subclasses are expected (null → `ArgumentNullException`);
  - only the throwing call goes inside the lambda;
  - one concept per test; test behaviour, not mechanism;
  - **arrange the state the action should change**, and assert the expected value (`Equal(expected)`) rather than `NotEqual(old)`;
  - never use `UtcNow` in tests;
  - subtype tests cover only what the subtype adds (delegation to `User` with one valid and one invalid case). They don't repeat `UserTests`.
- **Make tests fail once before trusting them**, by temporarily breaking the code: changing `record` to `class`, moving a guard, removing `: base(...)`.
- **ADRs** record one significant decision with real alternatives, and are never rewritten: add a dated "Update" note, or supersede the ADR. Conventions and business rules go in Design.md section 8.

## 8. Key design decisions (current)

- Clean Architecture with four layers and one test project per layer plus architecture tests (ADR 0001).
- **Users:**
  - `User` is the base type, with subtypes **Tenant**, **Employee** (abstract: **Manager**, **Technician**) and **Admin**, which is a direct subtype and not an employee. Table-per-type mapping.
  - Email is the only login identifier, unique and case-insensitive (`citext`).
  - `UserCredential` is a separate domain entity that owns the lockout policy (ADR 0002, with an update note: the entity now refuses a successful login while locked). Hashing goes behind `IPasswordHasher` (Application interface, Infrastructure implementation) in Week 3. The Application login use case checks `User.IsActive` and `IsLockedOut` first.
- **Tenant:** no status column, because `is_active` and the lease already cover it. Optional emergency contact, with a check constraint so name and phone are both set or both null. The tenant's unit comes from the lease, not from a column. The "at least 18" rule applies at lease start, in M3.
- **Employee:**
  - hire date, termination date, employment status (**Active, PendingTermination, Terminated**), a **required** emergency contact (needed legally and for safety), and `notes` (free text, editable by managers only);
  - **rehire reuses the same account**: `Rehire(hireDate)` sets the status to Active, records the hire date, clears the termination date, and activates the account. The previous period is overwritten, and managers record it in `notes`;
  - termination is blocked while a technician has open assigned tickets (PendingTermination). The manager reassigns them, becoming `created_by`, and then termination is finalised: status Terminated, `is_active` false.
- **Bootstrapping:** an EF Core seeder creates one admin from environment variables if none exists. `.env.example` lists the `POSTGRES_*` and `ADMIN_*` variables.
- **Other decisions recorded in Design.md** (still current):
  - JWT in HttpOnly cookies (30-minute access token, 7-day refresh token rotated on use);
  - Problem Details for errors;
  - Serilog;
  - no API versioning;
  - Docker for the database only until M6;
  - leases only Active or Ended, with renewal by extending the end date and no overlapping leases;
  - `can_request_move_out` on Lease;
  - ticket workflow Open → In Progress → Work Done → Resolved → Closed, where Closed is final and every status change needs a comment;
  - an append-only `ticket_event` table;
  - charges and payments with derived states, and voiding by managers only.

## 9. Recent commits (all pushed, CI green)

| Commit | Content |
| --- | --- |
| `1cecdaa` | `.gitattributes`, LF renormalisation |
| `118a2d6` | `.editorconfig` moved to the root; README database step; `Architecture.md` deleted; ADR 0002 note |
| `2531e74` | `UserCredential`: EF Core constructor, refuses login while locked |
| `a1b08b7` | `EmergencyContact` and its tests |
| `1d09543`, `92e3f04` | First folder shortening; tenant status dropped |
| `b5cff59`, `0e577bd` | `Tenant` and its tests; Employee emergency contact required |
| `18dde8f` | `Backend`/`Tests` case renames; namespaces follow folder paths; `PhoneNumber` rename |
| `a6f8ffa` | `Admin` and its tests |
| `fab391f`, `1d7a377` | `docs/context.md` added; session summaries and the outdated `.mmd` ER diagrams deleted (HEAD) |

## 10. Next steps and open items

**Next: `Employee`** (abstract), then `Manager` and `Technician`, with tests for each.

State at the end of session 5 (2026-12-05):
- **Uncommitted work in progress:** `Backend/Domain/Users/Employees/Employee.cs`, an empty `public abstract class Employee : User`. Its namespace line says `...Domain.Users.Tenants`, which doesn't match the folder; by the naming rule it should be `PropertyManagement.Backend.Domain.Users.Employees`. A sub-folder per type group (`Users/Employees/`) is new: if it's kept, decide whether `Tenant` and `Admin` also move into sub-folders, so the structure stays consistent.
- **Employment status decided: an enum** (`EmploymentStatus`, own file next to `Employee`). Member names still open: Mauricio proposed `Active, Pending, Terminated`. Claude recommended `PendingTermination` instead of `Pending`, because `Pending` is ambiguous and Design.md 5.6 and the rules above use `PendingTermination`. If `Pending` is kept, update Design.md 5.6 to match.
- Enum guidance given: the default value is the member equal to 0, so the constructor should set the status explicitly; consider explicit values (`Active = 0, ...`) so reordering can't change them; store it as a string in the database (`HasConversion<string>()`) when writing the mappings.
- **The transition methods** (start termination, cancel termination, finalise termination, rehire) will be worked out while implementing. Check them against the Design.md 5.6 state diagram: for each one, which source statuses are allowed, what it changes (status, dates, `IsActive`), and what input it needs. A call from the wrong status throws `InvalidOperationException`. Each transition needs at least one test from an allowed status and one from a wrong status.

Also part of Employee: hire date, termination date, a required `EmergencyContact` (validated, not nullable), `notes` with an intent method, and whether `Rehire` and finalising termination call `Activate()`/`Deactivate()`.

**Rest of M1 Week 2:** EF Core mappings (TPT, credentials table, `citext` unique email, `EmergencyContact` as a complex or owned type, and the tenant check constraint), the first migration, and Testcontainers persistence tests.

**Open items:**
- How the API reads configuration (admin credentials, connection string) under `dotnet run`, which doesn't read `.env`. Postponed until the API is first run.
- Whether to replace `string Email` with an `Email` value object (stored with a value converter so the `citext` unique index still works).
- Optional: add "employment period history" to Future improvements (the trade-off of the rehire decision).
- Optional: a DataAnnotations architecture rule; `concurrency` and `cancel-in-progress` in CI; checking newer action versions (checkout v7, setup-dotnet v6).
- The README still describes the old feature set and needs rewriting eventually.
- **Planned ADRs:** 0003 table-per-type for the `User` hierarchy, written with the EF Core mappings (end of Week 2); 0004 how errors travel from the domain to HTTP (exceptions vs a Result type, mapping to Problem Details), written with the first use case and endpoint (Week 3).
- Other candidate ADRs:
  - PostgreSQL-specific features (exclusion constraints, `citext`);
  - JWT in HttpOnly cookies;
  - no MediatR or AutoMapper;
  - Testcontainers instead of an in-memory database;
  - the Postgres 18 data directory layout.
