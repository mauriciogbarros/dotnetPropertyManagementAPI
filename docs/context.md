# Project Context (sessions 1–7, 2026-11-18 to 2026-12-09)

Condensed input for future sessions. It replaces the earlier per-session summaries, which have been deleted. Where an earlier decision was later reversed, only the current decision is recorded here. Update this file at the end of each session, keeping it to at most about a quarter of Claude's context window.

---

## 1. Working agreement

- The main goal is **learning**. Claude is a **guide**: it explains concepts and reasoning, gives hints and small examples, and reviews attempts. **Mauricio writes the code.**
- Claude changes files directly **only when explicitly asked**, and commits only when asked (a deletion request is not a commit request). That usually means repetitive or mechanical work: docs, ADRs, renames, project files, commits and pushes, summaries. When asked to "review", Claude reviews and does not edit code.
- **Workflow:** write a piece, ask for a review, fix, and repeat until the build, `dotnet format --verify-no-changes`, and `dotnet test` are all clean. Then commit, with Claude doing it when asked.
- **Reviews should:**
  - build, test and format-check first, and report the results;
  - name the file and line;
  - explain *why*, not just what;
  - check whether each test would still pass if the code were wrong;
  - suggest temporarily breaking the code to see a test fail (and remind that the break is undone afterwards).
- **Design discussions:** Claude gives a recommendation with trade-offs; Mauricio decides. Once decided, Claude updates Design.md (and ADRs) when asked, listing the changes first when they are large.
- **Commits:** small and focused, on `main`, pushed, with the result of the GitHub Actions run checked (`gh run watch`). Docs and code go in separate commits. Untracked work in progress stays out of a commit, and the committed tree must build without it (CI sees only committed files). The commit message ends with the `Co-Authored-By` line given by the harness.
- Never repeat real credentials in docs or summaries. The old hardcoded values are still in git history.

## 2. Project

- A portfolio **Property Management API** for one residential building: units, tenants, leases, move-outs, rent charges and payments, and maintenance tickets with a full event timeline.
- **Stack:** .NET 10 (SDK pinned to `10.0.402`), ASP.NET Core, EF Core with PostgreSQL 18.7, and a minimal Blazor WebAssembly frontend. xUnit for tests, NetArchTest for architecture tests, Testcontainers planned.
- **Key docs:**
  - `docs/Design.md`: entities, ER diagrams (the only source for them), workflows, permission matrix, business rules, the **decision log (section 8)**, and future improvements (section 9);
  - `docs/Plan.md`: milestones and layout (the `Wage` type and mapping moved to M1 Week 2, wage-change endpoints stay in M2 Week 6, labor cost for M5 Week 16);
  - `docs/adr/`: ADRs 0001–0003;
  - `docs/context.md`: this file.
- **Milestones:** M0 foundations (done); **M1 identity and accounts (weeks 2–4, in progress)**; M2 building structure; M3 leasing; M4 maintenance tickets; M5 financial milestone; M6 hardening and release.

## 3. Repository layout (current)

```text
.gitattributes              (* text=auto eol=lf)
.editorconfig               (repo root, root = true)
.github/workflows/ci.yml
.vscode/settings.json       (files.insertFinalNewline)
docs/  Design.md, Plan.md, context.md,
       adr/0001-clean-architecture-with-enforced-layers.md,
       adr/0002-user-credentials-in-domain.md,
       adr/0003-owned-value-object-histories.md
README.md
PropertyManagement/
  PropertyManagement.slnx   (solution folders /Backend/, /Tests/, /Tests/Integration/, /Tests/Unit/)
  Directory.Build.props     (net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors)
  Directory.Packages.props  (central package versions)
  global.json  docker-compose.yml  .env.example  (.env is git-ignored)
  Backend/{Domain,Application,Infrastructure,Api}/<Layer>.csproj
  Backend/Domain/Guard.cs          (shared argument checks)
  Backend/Domain/Users/Employees/   (Employee, EmploymentStatus, Manager)
  Backend/Domain/Notes/             (untracked, work in progress)
  Tests/Architecture/ArchitectureTests.csproj
  Tests/Unit/{Domain,Application}/<Layer>Tests.csproj   (Domain: UserTestData.cs, Users/, Users/Employees/)
  Tests/Integration/{Api,Infrastructure}/<Layer>Tests.csproj
  Frontend/                 (empty, added in M1)
```

- **Naming rule: namespace = folder path.** Every `.csproj` sets `AssemblyName` and `RootNamespace` explicitly: `PropertyManagement.Backend.<Layer>`, `PropertyManagement.Tests.Unit.<Layer>`, `PropertyManagement.Tests.Integration.<Layer>`, `PropertyManagement.Tests.Architecture`.
- Test projects are named `<Layer>Tests.csproj` because a solution folder can't hold two projects with the same name. The test projects reference `..\..\..\Backend\...`; the Architecture project references `..\..\Backend\...`.
- **Folders for type groups:** `Users/Employees/` holds `Employee`, `EmploymentStatus`, `Manager`, `Technician`, and later `Wage` (namespace `PropertyManagement.Backend.Domain.Users.Employees`). `Tenant` and `Admin` stay flat in `Users/`.
- **Dependencies point inward only:** Application → Domain; Infrastructure → Application and Domain; Api → Application and Infrastructure.

## 4. Tooling, CI, environment

- **CI** (`ci.yml`) runs on push to `main` and on PRs, on `ubuntu-latest`, with `actions/checkout@v5` and `actions/setup-dotnet@v5`. `global-json-file: PropertyManagement/global.json` makes it install exactly `10.0.402`, because `setup-dotnet` ignores `rollForward`. The steps, run in `PropertyManagement/`, are restore, `format --verify-no-changes`, `build --no-restore` and `test --no-build`. Every push so far has passed.
- **Code style** (`.editorconfig`): LF line endings, 2-space indent, file-scoped namespaces; explicit types unless obvious; `_camelCase` private fields, including `private const` in tests; `I` prefix for interfaces, `T` for type parameters; all as warnings, and warnings are errors. Trailing whitespace and a missing final newline are the most frequent format failures; `dotnet format` fixes both.
- **Line endings:** the root `.gitattributes` enforces LF when files are staged.
- **Docker on macOS:** **Colima** provides the daemon (`colima start` after a reboot). Compose runs from `PropertyManagement/`. Postgres 18 needs the volume mounted at `/var/lib/postgresql`. Credentials come from `.env` (`POSTGRES_PASSWORD` is required); they're applied only when an empty volume is first initialised; `down -v` deletes the data.
- **Testcontainers + Colima:** `~/.testcontainers.properties` (user-level, not in the repo) sets `docker.host` to Colima's socket and `docker.socket.override=/var/run/docker.sock` for Ryuk. Untested until the first Testcontainers test runs.
- **macOS trap:** the file system ignores letter case, so Git doesn't see case-only renames. Use `git mv a tmp && git mv tmp A`.
- **Restructuring tips:** delete `bin/` and `obj/` after moving projects; "Developer: Reload Window" if VS Code recreates old folders; after any namespace change, update the architecture test constants and re-run the break-a-rule experiment.
- **Setting work aside:** `git stash push -u -- <path>` stashes untracked files too; `git stash pop` brings them back.

## 5. Architecture tests (`Tests/Architecture/LayerDependencyTests.cs`)

- Four NetArchTest rules: Domain does not depend on Application, Infrastructure or Api; Domain does not depend on `Microsoft.EntityFrameworkCore`; Application does not depend on Infrastructure or Api; Infrastructure does not depend on Api.
- Namespace constants such as `"PropertyManagement.Backend.Application"`; assemblies located with `typeof(Backend.<Layer>.AssemblyReference).Assembly`.
- **NetArchTest matches namespace text by prefix.** A stale constant makes a rule match nothing, and it passes silently.
- **Experiment after any restructure:** add a Domain type that uses a type from `PropertyManagement.Backend.Infrastructure.Fake`; `Domain_ShouldNotDependOn_OtherLayers` must fail. Then delete the temporary files.
- **Known limits:** an outward project reference is already blocked by MSBuild; an unused package reference isn't detected; `[Key]` (DataAnnotations) isn't caught by the EF Core rule.

## 6. Domain model so far (`Backend/Domain/`)

| Type | Summary |
| --- | --- |
| `Entity` | Abstract. `public Guid Id { get; }`, set in a protected constructor with `Guid.CreateVersion7()`. Equality by Id is deferred. |
| `User` | Abstract partial. `FirstName`, `LastName`, `PhoneNumber`, `Email` are plain `{ get; private set; }` properties. Validation lives in `private static` helpers that return the clean value: `Required(value, paramName)` (`ThrowIfNullOrWhiteSpace`, then `Trim()`) and `ValidEmail(email)` (`Required`, then the pattern `^[^@\s]+@[^@\s]+\.[^@\s]+$`). The constructor and `UpdatePersonalInfo` check every value into locals first and assign only afterwards, so a failed update changes nothing. `DateOfBirth` is a plain auto-property; the rule "at least 18" (`dateOfBirth > today.AddYears(-18)` throws) lives in `private static CheckDateOfBirth(dateOfBirth, today)`. `IsActive` (set to `true` in the constructor, no initializer). `CreatedAt`/`UpdatedAt` (non-nullable `DateTimeOffset`, set **only** by a future `SaveChanges` interceptor). Constructor `(firstName, lastName, phoneNumber, email, dateOfBirth, DateOnly today)`. `UpdatePersonalInfo(DateOnly today, string? firstName = null, ..., string? email = null, DateOnly? dateOfBirth = null)`: throws `InvalidOperationException` if inactive; `null` means "leave unchanged", blank throws. `Activate()` and `Deactivate()` are **protected** (subtypes expose their own transitions); `protected CheckIsActive()` guards every update method. There is no separate `UpdateEmail`. |
| `UserCredential` | `sealed`, not an `Entity`. `UserId` is both PK and FK (`Guard.ThrowIfEmpty`). `PasswordHash`, `FailedAttempts`, `LockoutEnd?`, `LastLogin?`. `MaxFailedAttempts = 3`, `LockoutDuration = 2h`. `RecordFailedLogin(now)` (ignored while locked; reaching the limit calls `LockOut(now)`, which restarts the count), `RecordSuccessfulLogin(now)` (throws while locked), `ResetPasswordHash(hash)`, `IsLockedOut(now)`. Reset and successful login share `private ClearLockout()`. ADR 0002. |
| `EmergencyContact` | `sealed record` value object. `Name` and `PhoneNumber` get-only, validated, then trimmed. Private constructor for EF Core. |
| `Tenant` | `sealed`, derives from `User`. `EmergencyContact?` (optional). Constructor: the six `User` parameters plus `EmergencyContact? emergencyContact = null`. `UpdateEmergencyContact(contact)` (`ThrowIfNull`, then `CheckIsActive`), `RemoveEmergencyContact()` (`CheckIsActive`). No status property and, until M3, no way to deactivate. |
| `Admin` | `sealed`, derives from `User`, no data of its own. Constructor with the six `User` parameters. |
| `EmploymentStatus` | `byte` enum: `Active = 0, PendingTermination = 1, Terminated = 2`. |
| `Employee` | Abstract, derives from `User`. `HiredBy` (`Guid`), `TerminatedBy` (`Guid?`, who initiated the termination), `HireDate`, `TerminationDate?`, `Status`, `EmergencyContact` (required). Constructor: the six `User` parameters plus `(Guid hiredBy, DateOnly? hireDate, EmergencyContact emergencyContact)`. `UpdateEmergencyContact`. `InitiateTermination(terminationDate, today, initiatedBy)` (sets the date and `TerminatedBy`), `CancelTermination(cancelledBy)` (clears both), `Rehire(hireDate, hiredBy, today)` (clears both, `Activate()`), `protected FinalizeTerminationCore(today, finalizedBy)` (moves a future date to today, keeps `TerminatedBy`, Terminated, `Deactivate()`). Private helpers: `GetHireDate` (past throws, else `hireDate ?? today`), `CheckTerminationDate`, `CheckEmploymentStatus(required)`, `CheckActorId` (`Guard.ThrowIfEmpty`, then the employee's own `Id` throws `InvalidOperationException`). Argument checks run before the status check. |
| `Manager` | `sealed`, derives from `Employee`, no data of its own. `FinalizeTermination(today, finalizedBy)` calls `FinalizeTerminationCore`. |
| `Technician` | `sealed`, derives from `Employee`, no data of its own yet (skills in M2). `FinalizeTermination(today, finalizedBy, unresolvedAssignedTicketCount)`: a negative count throws `ArgumentOutOfRangeException` (`ThrowIfNegative`), above 0 throws `InvalidOperationException`, then `FinalizeTerminationCore`. `IsAssignable => Status == Active` (not `IsActive`: pending termination is still active but not assignable). |
| `Guard` | `internal static` in `Backend/Domain`. `ThrowIfEmpty(Guid value)` throws `ArgumentException`; the parameter name comes from `[CallerArgumentExpression]`. |

**Tests** (`Tests/Unit/Domain/`): `UserTestData`, and in `Users/`: `UserTests`, `UserCredentialTests`, `EmergencyContactTests`, `TenantTests`, `AdminTests`, `Employees/EmployeeTests`, `Employees/ManagerTests`, `Employees/TechnicianTests`, `Employees/WageTests`. **160 domain and 4 architecture tests pass.** `EmployeeTests` has state-assertion helpers (`AssertActiveWithoutTermination`, `AssertPendingTermination`, `AssertTerminated`); `TechnicianTests` has `AssertStillPendingTermination` (status, date, `TerminatedBy`, `IsActive`); `UserCredentialTests` has `CreateLockedOutUserCredential()`, which loops `MaxFailedAttempts`; `LayerDependencyTests` has `AssertNoViolations(result, layer)`.

**Test doubles for abstract types** are `private sealed class`es nested in the test class (`TestUser`, `TestEmployee`), with public `Call...` wrappers for protected members (`CallActivate`, `CallDeactivate`, `CallFinalizeTerminationCore`). A `file` class can't appear in a member signature of the public test class (CS9051), and the factory has to return the test type to reach the wrappers.

## 7. Domain and testing conventions (also in Design.md section 8)

- **Private setters.** State changes go through methods named after the business action. Validation lives in `private static` helpers shared by the constructor and update methods: `Check...` when it only throws, a noun-like name (`Required`, `ValidEmail`, `GetHireDate`) when it returns the clean value. Validating inside a setter is avoided, because the setter runs at assignment time, which makes "check before assigning" impossible across several properties.
- **Invalid input** throws `ArgumentException`. **A call that's invalid in the current state** throws `InvalidOperationException`.
- **Checking required parameters:** reference types with `ThrowIfNull` / `ThrowIfNullOrWhiteSpace`. Value types (`Guid`, `DateOnly`, `int`) can't be null: check their meaningful default instead. **Required ids use `Guard.ThrowIfEmpty(id)`** (`Backend/Domain/Guard.cs`), never a hand-written `== Guid.Empty` check; new shared argument checks go into `Guard` too. Never `ThrowIfNullOrWhiteSpace(x.ToString())`, which can never fail.
- **Partial updates:** nullable parameters, where `null` means "not provided". Blank strings are invalid input and must throw, never be silently ignored.
- **Null checks come before `.Trim()`,** and the trimmed value is what gets stored.
- **EF Core constructors:** a non-public parameterless constructor with the comment `// Used by EF Core when loading from the database.`; `private` in sealed classes, `protected` in abstract ones. Non-nullable reference properties get `= null!`. A property initializer doesn't call the setter, so no validation runs on load.
- **`= null!` vs `?`:** `= null!` for a property EF Core will fill in; `?` only when null is a real state. A nullable parameter takes `= null`.
- **Subtype constructors must call `: base(...)`.**
- **Check before assigning:** a method runs every check before changing any state, so a failure leaves the object unchanged. When several values are checked, compute each into a local first, then assign them all. Argument checks come before state checks.
- **One rule, one method:** a rule used in two places (hire date, hired-by) lives in one `private` helper, so the copies can't drift apart.
- **Value objects as parameters:** a constructor takes the value object (`EmergencyContact`), not its loose parts, so validation exists once and parameters can't be swapped.
- **Time:** the domain never reads the clock.
  - **Calendar dates** (birth, hire, termination, "today"): `DateOnly`. Rules take a `DateOnly today`, which the Application layer computes once per request by converting `TimeProvider`'s current time to the **building's time zone** (a configuration setting).
  - **Moments** (timestamps, lockout): `DateTimeOffset` in UTC, passed as `now`. Converted to local time only for display. `DateTime` is not used in the domain: its `Kind` is ignored in comparisons, local time has DST jumps, and Npgsql only writes UTC `DateTime`s to `timestamptz`.
- **Value objects** are `sealed record`s with explicit constructors and get-only properties (no `init`, because `with` skips validation).
- **Owned collections:** a private `List<T>` field exposed as `IReadOnlyList<T>`; changes go through an intent method. LINQ `Append` returns a new sequence and does not add anything. EF Core does not guarantee load order, so find "current" entries by date, not position.
- **Tests:**
  - named `Method_Scenario_ExpectedResult`;
  - one factory per test class with optional parameters and valid defaults (`??` for non-constant defaults);
  - **all shared test values live in `UserTestData`** (`Tests/Unit/Domain/UserTestData.cs`, `internal static`, used as `UserTestData.X`, not `using static`, because `UserTestData.EmergencyContact` would clash with the type). Mauricio's rule (2026-12-10): test values go there, not in local fields, even when one class uses them; the Unit part of the domain will get its own `UnitTestData`. Besides the valid user values it holds `Today`, `HiredBy`, `ActorId`, `OtherActorId` (a second actor, so a failing action that wrongly wrote the actor is caught), `TerminationDate` (`Today + 14`) and `RehireDate` (`Today + 30`; rehire tests use it as `today` so the new hire date differs from the original one), the wage values `HourlyWage`, `EffectiveFrom`, `SetBy`, `NoteId`, and the credential values `UserId`, `PasswordHash`, `ResetPasswordHash`, `Now` (a fixed moment), `LockoutEnd`, `BeforeLockoutEnd`, `AfterLockoutEnd`. Constants concatenate inside attributes: `[InlineData(" " + UserTestData.EmergencyContactName + " ")]`;
  - a **fixed** `UserTestData.Today` and `UserTestData.Now`; never `UtcNow` or `DateTime.Now` in tests;
  - an optional parameter whose `null` is a valid value (like `Wage`'s `noteId`) has no `??` default in the factory, so the null case stays testable;
  - `[Theory]` with `null`, `""`, `"   "` for blank-string checks (on partial updates only `""` and `"   "`, since `null` means unchanged);
  - boundary tests sit exactly on the edge (turns 18 today: accepted; turns 18 tomorrow: throws);
  - `Assert.Throws` for an exact type, `ThrowsAny` only when subclasses are expected;
  - a failing action also asserts that state is unchanged, and passes values that **differ** from the current state (otherwise an early write is invisible);
  - helpers for arrange and assert (state-assertion helpers, `Create...` helpers for a given state), never for the act: the call under test stays visible in each test;
  - every test asserts something;
  - subtype tests cover only what the subtype adds (plus one valid and one invalid delegation case).
- **Make tests fail once before trusting them**, by temporarily breaking the code, then undo the break. Never change a test to match a temporary break.
- **ADRs** record one significant decision with real alternatives, and are never rewritten once committed: add a dated "Update" note, or supersede the ADR.

## 8. Key design decisions (current)

- Clean Architecture with four layers and one test project per layer plus architecture tests (ADR 0001).
- **Users:**
  - `User` is the base type, with subtypes **Tenant**, **Employee** (abstract: **Manager**, **Technician**) and **Admin**. Table-per-type mapping.
  - Email is the only login identifier, unique and case-insensitive (`citext`).
  - **Every user is at least 18 when the account is created** (all user types). This also guarantees the M3 lease rule "at least 18 at lease start".
  - **An inactive user cannot be updated.** Reactivation comes first (a new lease for a tenant, rehire for an employee).
  - `UserCredential` is a separate domain entity that owns the lockout policy (ADR 0002).
- **Tenant:** no status column. Optional emergency contact (check constraint: name and phone both set or both null). The unit comes from the lease.
- **Admin:** exactly one admin, **never deactivated**. Creates, views, edits, **terminates and rehires** manager accounts (deactivating a manager = terminating them); keeps changing any account's email, and unit structure. In practice it creates only the first manager at installation, or a new manager as a recovery when none is left. It sets a manager's wage when creating or rehiring them, its only wage action, and never sees wage history. It cleans up pre-installation employee data (for example past termination dates) during installation.
- **Employee:**
  - hire date (**today or later**, at hire and rehire; existing staff at installation get the installation date), `hired_by`, termination date, `terminated_by` (who initiated it; FK to `user`, nullable, set and cleared with the termination date), `EmploymentStatus` (`Active = 0, PendingTermination = 1, Terminated = 2`, `byte`-backed enum, stored as a string later), **required** emergency contact;
  - **`hired_by` is a non-nullable `Guid`, a foreign key to `user`**: a manager, or the admin for manager accounts. The Application layer enforces who may hire;
  - owns its **wage history** (ADR 0003, see below); created with an initial wage, and rehire sets a new one;
  - **notes** are `EmployeeNote`: an append-only journal about one employee (author, time, text), its own aggregate, written by managers, never about themselves (the admin writes one only with a manager's wage change). A generic note about any entity waits until a second use appears (its own ADR);
  - **termination** (same state machine for managers and technicians): `InitiateTermination(terminationDate, today, initiatedBy)` Active → PendingTermination, termination date required, today or later and not before `HireDate`; `CancelTermination(cancelledBy)` PendingTermination → Active, clears the date; `FinalizeTerminationCore(today, finalizedBy)` PendingTermination → Terminated and `Deactivate()`. Finalising early (termination date after today) moves the termination date to today; a date already passed stays unchanged. **Finalising before `HireDate` throws `InvalidOperationException`** (decided 2026-12-11), so the termination date is never before the hire date and the first wage is never removed. **Technician** finalisation also takes the **unresolved** assigned-ticket count (Open, In Progress, Work Done; from the Application layer) and throws if it's above 0. Resolved counts as finished for the technician; the manager still closes it;
  - **pending termination and tickets:** a technician pending termination gets no new tickets (`Technician.IsAssignable` = Active only; the notice-period trade-off is accepted). They finish what they can; the manager reassigns tickets as agreed with them, recorded in an employee note; the ticket's reassignment comment stays neutral (comments are permanent and visible to tenants);
  - **reassignment:** while Open; In Progress or Work Done only when the assigned technician is pending termination (otherwise cancel and open a new ticket); never Resolved or Closed. **A comment is required for every reassignment** (not for the first assignment), linked from the `Unassigned` and `Assigned` events. The status is kept. The earlier `created_by` wording for technician tickets was an error and is gone (it applies only to move-outs);
  - **rehire** reuses the account: `Rehire(hireDate, hiredBy, today)` Terminated → Active, new hire date and `hired_by`, clears the termination date, `Activate()`. The previous period is recorded as a note. Personal-data updates are a separate step after rehire;
  - wrong-status calls throw `InvalidOperationException`; each transition needs a test from an allowed status and one from a wrong status.
  - **who terminates:** a manager terminates other employees, managers included, never themselves; the admin terminates manager accounts. **The self check is in the domain**: initiate, cancel and finalise each take the actor's id; `Guid.Empty` throws `ArgumentException`, the employee's own `Id` throws `InvalidOperationException`. Role checks stay in the Application layer. Terminating the last active manager is allowed (the admin creates or rehires one if needed);
  - **rehire** by a manager, or by the admin for manager accounts; **rehire sets a new wage** (so `Rehire` will take a wage once `Wage` exists), and the new hire date must be **after** the previous termination date;
  - **wages (decided 2026-12-10, ADR 0003 update):** `ChangeWage(hourlyWage, effectiveFrom, today, changedBy, noteId)` in the domain now (endpoints in M2 Week 6). It requires a note id, `effectiveFrom` today or later and after the latest start, status Active (not pending), and refuses `changedBy == Id`. A manager's wage is changed by another manager, or by the admin when no other active manager exists (Application). `HourlyWage` > 0 with at most 2 decimals, checked in the domain. `FinalizeTerminationCore` only closes the single open wage on the final termination date and never removes an entry (decided 2026-12-11, ADR 0003 update): `InitiateTermination` is refused while a wage starts after the termination date, an early finalise while a wage starts after `today`, and a scheduled wage can be cancelled (removed, previous one reopened) while Active, built with `ChangeWage`; rehire starts a new wage after the gap. Personal data and the emergency contact stay editable while pending termination;
  - **notes:** managers write notes about other employees, never themselves; every employee can read the notes about themselves;
  - **deactivation:** tenants by a manager (M3); employees only through termination; the admin never.
- **Wage and rate histories (ADR 0003, with a 2026-12-08 update note):** value objects owned by `Employee` (`Wage`) and `Unit` (`Rate`), `sealed record`s with no id of their own. Key `(owner id, effective_from)`, the owner id as a shadow foreign key via `OwnsMany`. `EffectiveTo` stored, `null` for the current entry; adding an entry closes the previous one (replaced with a new instance) and its `EffectiveFrom` must be later than the latest. `Wage.SetBy` and `Rate.SetBy` (renamed from `ChangedBy`, 2026-12-10) are non-nullable `Guid`s; `set_by` on wages is a foreign key to `user`. `Wage` also has `Guid? NoteId` (empty at hire and rehire). This is an exception to the "every history is its own entity" rule in Design.md section 8, to be reviewed as the model evolves. To verify with Testcontainers: replacing an owned entry with the same key in one `SaveChanges`.
- **Bootstrapping:** an EF Core seeder creates one admin from environment variables if none exists.
- **Other decisions recorded in Design.md:** JWT in HttpOnly cookies (30-minute access, 7-day refresh rotated on use); Problem Details for errors; Serilog; no API versioning; Docker for the database only until M6; leases only Active or Ended, renewal by extending the end date, no overlaps; `can_request_move_out` on Lease; ticket workflow Open → In Progress → Work Done → Resolved → Closed (final, every status change needs a comment); append-only `ticket_event`; charges and payments with derived states, voiding by managers only.

## 9. Recent commits (all pushed, CI green)

| Commit | Content |
| --- | --- |
| `a1b08b7` | `EmergencyContact` and its tests |
| `b5cff59`, `0e577bd` | `Tenant` and its tests; Employee emergency contact required |
| `18dde8f` | `Backend`/`Tests` case renames; namespaces follow folder paths |
| `a6f8ffa` | `Admin` and its tests |
| `fab391f`, `1d7a377`, `15a8dad` | `docs/context.md` added and updated; outdated files deleted |
| `adbc97d` | Design.md: employee lifecycle, owned histories, admin rules, 18-at-signup, inactive users, building time zone; ADR 0003 |
| `05dcfa3` | `User`, `Tenant`, `Admin` take `DateOnly today`; validation in setters; partial `UpdatePersonalInfo`; boundary tests |
| `f911697` | Design.md: `hired_by`/`changed_by` to `user`, termination date rules; ADR 0003 update note; this file |
| `8f6c9f4` | `Activate`/`Deactivate` protected; `CheckIsActive`; Tenant inactive guards; `UserTests` wrappers |
| `b8d2e9c` | `Employee`, `EmploymentStatus` and `EmployeeTests` (33 tests) |
| `76ba66c` | Design.md: protected activation decision; this file |
| `3d1bd4b` | Message wording in `User` and `Employee` |
| `872ecd4` | Design.md: manager termination, admin and notes rules; this file |
| `207c833`, `02f0796` | Design.md and this file: `terminated_by` and the domain self-termination check |
| `e05c313` | `Manager`; `TerminatedBy` and actor parameters; `FinalizeTerminationCore`; `EmployeeTests` helpers |
| `06870a0` | `TestData`; `UserCredentialTests`, `EmergencyContactTests`, `LayerDependencyTests` tidied |
| `3d6114e` | `User` checks all values before assigning and trims them; `Guard`; `UserCredential` sealed with `ClearLockout` |
| (session 7 end) | This file: `TestData` and `Guard` conventions |
| `4454a68` | Design.md and this file: technician assignment and reassignment rules |
| `f3857d1` | `TestData.OtherActorId` and `RehireDate`; `EmployeeTests` uses them |
| `d900d22` | `Technician` and `TechnicianTests` (11 tests) |
| `d68ed48`, `f4b8638` | Plan.md and this file: `Wage` moved to M1; Design.md and ADR 0003: wage change, employee note and termination wage rules |
| `3ee443b` | `TestData` renamed `UserTestData`; credential values moved into it |
| `2c68022` | `Wage` and `WageTests` (11 tests) |
| `abfcedb` | Design.md, ADR 0003 and this file: termination never removes wages; a scheduled wage blocks initiating or finalising early |
| `c3e4c20` | Wage history in `Employee` (constructor, finalise, rehire, `GetWageOn`), `UserTestData.OtherHourlyWage`, 14 wage tests in `EmployeeTests` |

## 10. Next steps and open items

**Next: `EmployeeNote`, then `ChangeWage`.** `Wage` (`2c68022`) and the wage history in `Employee` (`c3e4c20`) are done. `Technician` is done (`d900d22`); its skills come in M2.

- `Wage` (`sealed record`, built): `HourlyWage` (> 0, at most 2 decimals; trailing zeros like `10.500M` are accepted), `EffectiveFrom`, `EffectiveTo?` (not before `EffectiveFrom`), `SetBy` (guarded), `NoteId?` (not `Guid.Empty`), and `ClosedOn(effectiveTo)`, which returns a closed copy and throws if already closed. No `today` in `Wage`.
- Wage history in `Employee` (built, `c3e4c20`): `_wageHistory` exposed as `WageHistory` with `AsReadOnly()`; the constructor takes `decimal hourlyWage` after `hireDate` and adds the first open wage (from `HireDate`, `SetBy = hiredBy`, no note); `FinalizeTerminationCore` refuses `today < HireDate`, finds the open wage with the private `GetOpenWageIndex()` (throws if none, before any assignment) and closes it on the final termination date; `Rehire(hireDate, hiredBy, today, hourlyWage)` checks the status first, then requires the new hire date after `TerminationDate`, and adds a new open wage. `GetWageOn(date)` is public, takes a required date, and returns `null` when no wage applies (before hire, in a gap). Decided in session 8: no public parameterless "current wage" method, because the open wage is not the current one when a change is scheduled. Wage tests compare against an expected `Wage` (record equality); `GetWageOn_DayBeforeHire_ReturnsNull` uses a closed wage so it catches an `&&`/`||` precedence bug. The "refused while a wage starts after the termination date" checks and cancelling a scheduled wage are built and tested with `ChangeWage`.
- `EmployeeNote` (`sealed`, `Entity`): `EmployeeId`, `WrittenBy`, `WrittenAt` (UTC moment), `Text` (required, trimmed); ids guarded; `WrittenBy == EmployeeId` throws.
- `ChangeWage` (it reuses `GetOpenWageIndex()`), cancelling a scheduled wage, and the termination checks against scheduled wages, as decided above.
- `Tenant`'s inactive-guard tests wait until `Tenant` has a deactivating transition (M3).

**Generic notes are deferred.** Mauricio proposed one `note` table where `WrittenTo` can be any entity. Claude's concerns: no foreign key possible, permissions need the target's type (suggest a `TargetType` column), overlap with ticket comments and move-out reasons. For now notes are `EmployeeNote` only; revisit with an ADR when a second use appears.

**Rest of M1 Week 2:** EF Core mappings (TPT, credentials table, `citext` unique email, `EmergencyContact` as a complex or owned type, the tenant check constraint, owned wage history), the first migration, the `SaveChanges` interceptor for `CreatedAt`/`UpdatedAt`, and Testcontainers persistence tests.

**Open items:**

- Where the "today in the building's time zone" helper lives (decide with the first use case).
- How the API reads configuration (admin credentials, connection string, building time zone) under `dotnet run`, which doesn't read `.env`.
- Whether to replace `string Email` with an `Email` value object.
- The README: rewrite eventually; mention that nobody changes their own wage (with a single manager, only the admin can change it), that pre-installation staff get the installation date as hire date, and that direct database fixes by the admin bypass domain rules.
- Optional: "employment period history" in Future improvements; a DataAnnotations architecture rule; CI `concurrency`; newer action versions.
- **Planned ADRs:** 0004 table-per-type for the `User` hierarchy (with the EF Core mappings); 0005 how errors travel from the domain to HTTP (with the first use case and endpoint); possibly an ADR for the generic notes table.
- Other candidate ADRs: PostgreSQL-specific features (exclusion constraints, `citext`); JWT in HttpOnly cookies; no MediatR or AutoMapper; Testcontainers instead of an in-memory database; the Postgres 18 data directory layout.
