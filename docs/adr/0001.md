# ADR 0001: Clean Architecture with enforced layer dependencies

**Status:** Accepted
**Date:** 2026-11-27
**Related:** [Design.md, decision log](../Design.md#8-decision-log), [Plan.md, approach](../Plan.md#1-approach)

## Context

The system has a rich domain: a ticket state machine with role-specific transitions, lease rules (no overlaps, one active lease per tenant, age check), effective-dated wage and rate histories, and a permission matrix that depends on both role and record ownership. Most of the project's value, and most of its risk, sits in these rules.

The forces at play:

- **The rules must be testable on their own.** Plan.md commits to TDD for the domain and application layers. That only works if business rules can run without a database, a web server, or a framework.
- **Persistence is PostgreSQL-specific.** The design relies on exclusion constraints, partial unique indexes, `citext`, and `xmin`. That is a good reason to keep EF Core and Npgsql details in one place, away from the rules they support.
- **DDD shapes the domain model.** Entities with behaviour and aggregates that reference each other by ID work best when the domain is not shaped by persistence or HTTP concerns. Plan.md also specifies fluent EF configuration and no attributes on domain classes.
- **The project is a portfolio and learning piece.** Making the architecture visible and verifiable is part of the goal.
- **Conventions erode under time pressure.** A layer rule that exists only in a document will eventually be broken by a shortcut, such as an EF attribute on an entity or a repository called directly from a use case.

### Alternatives considered

- **Single project with folders** (`Controllers/`, `Services/`, `Data/`). Least ceremony, but nothing stops a dependency in the wrong direction, so the layering would be a convention only.
- **Vertical slice architecture** (one folder per feature, holding its endpoint, handler, and data access). Strong for CRUD-heavy systems and keeps related code together. Rejected because the rules here are shared across features (the ticket state machine is used by many endpoints), which favours a central, framework-free domain model. Vertical slices are still used for *delivery*: each milestone adds a thin slice through every layer.
- **Clean Architecture without enforcement.** The same structure, but relying on review alone. Rejected for the erosion reason above.

## Decision

The solution is split into four source projects, with dependencies pointing inward only:

| Project | May depend on | Holds |
| --- | --- | --- |
| `PropertyManagement.Domain` | nothing | Entities, value objects, domain rules and exceptions |
| `PropertyManagement.Application` | Domain | Use cases, interfaces for persistence and services, validation |
| `PropertyManagement.Infrastructure` | Application, Domain | EF Core, migrations, identity, email, and other implementations |
| `PropertyManagement.Api` | Application, Infrastructure | HTTP endpoints and composition (dependency injection) |

The rules are enforced in three layers of defence, each catching what the previous one cannot:

1. **Project references.** Because every reference points inward, any outward reference creates a cycle, and MSBuild refuses to build it.
2. **Architecture tests** (`PropertyManagement.Architecture.Tests`, NetArchTest), run in CI on every push to `main` and on every pull request:
   - Domain does not depend on Application, Infrastructure, or Api.
   - Domain does not depend on `Microsoft.EntityFrameworkCore`.
   - Application does not depend on Infrastructure or Api.
   - Infrastructure does not depend on Api.

   Each assembly is located through an empty `AssemblyReference` marker class, so the tests do not depend on any real domain type.
3. **Code review**, for what neither of the above can see (listed under Consequences).

Each test was made to fail on purpose before being trusted.

## Consequences

### Easier

- Domain and application rules can be unit-tested with no database, no mocks of EF Core, and no web host.
- Persistence details (constraints, migrations, `xmin`) stay in Infrastructure. Changing how something is stored does not touch the rules.
- A broken layer rule fails CI with the names of the offending types, instead of being discovered later in review or not at all.
- The architecture is documented by executable tests, not only by this text.

### Harder

- More projects and more ceremony. A simple feature touches several projects and needs an interface in Application with its implementation in Infrastructure.
- Data has to be mapped between layers (domain entities, persistence, request and response models). This is done by hand or with Mapperly, as decided in Plan.md.
- New contributors need to learn where each kind of code belongs.

### Known limits of the enforcement

- NetArchTest inspects the compiled types, not the project files. An **unused** package reference (for example EF Core added to Domain but never used) is not detected, because the compiler records no dependency. Only actually using a type fails the test. Review covers this case.
- The tests match **namespace names as text**, by prefix. They rely on namespaces matching project names, which is the .NET default. A type placed in a misleading namespace would make the rules unreliable.
- Data annotation attributes (`System.ComponentModel.DataAnnotations`, such as `[Key]` or `[Required]`) are not covered by the EF Core rule, although Plan.md excludes attributes from domain classes. A separate rule can be added if this becomes a problem.
- With the current inward references, MSBuild already blocks most layer violations. The layer tests mainly protect against a future change to the reference graph, such as an inward reference being removed and an outward one added.

### To keep doing

- Add a matching architecture rule whenever a new boundary is decided (for example ASP.NET Core types kept out of Application).
- Keep namespaces aligned with project and folder names.
- Supersede this ADR with a new one if the structure changes. Do not edit this one.
