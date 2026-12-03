# ADR 0002: User credentials as a separate domain entity

**Status:** Accepted
**Date:** 2026-12-03
**Related:** [ADR 0001](0001-clean-architecture-with-enforced-layers.md), [Design.md, entities](../Design.md#31-people-and-access), [Design.md, decision log](../Design.md#8-decision-log)

## Context

Design.md asks for "a pure domain `User` with a separate credentials table", kept apart "so the domain model has no authentication concerns". Session 3 left open where that credential type should live and how much behaviour it should have.

A credential is more than stored data. Login follows a policy: failed attempts are counted, too many failures lock the account for a period, and a successful login or a password reset clears that state. Wherever the credential lives, this policy has to live somewhere too.

The forces at play:

- **`User` must stay free of authentication.** Profile rules (names, email format, activation) and login rules change for different reasons and should not share a class.
- **The lockout policy is logic, and logic should be testable.** ADR 0001 puts rules where they can be unit-tested without a database or a web host.
- **Hashing is a technical concern.** Algorithms, work factors and libraries change over time and do not belong in the domain.
- **Time-dependent rules are hard to test** if they read the system clock. "Still locked at 11:59, unlocked at 12:01" must be checkable without waiting.
- **The project is a learning piece.** Building the login rules by hand is part of the goal, as long as the hashing itself uses a proven implementation.

### Alternatives considered

- **Credential columns on `User`.** The simplest mapping, but it puts authentication data and rules into the class Design.md wants to keep pure. Rejected.
- **ASP.NET Core Identity.** Mature and complete, but it brings its own user model, tables, and conventions. That would conflict with the `User` hierarchy (table-per-type, email as the only identifier) and hide the rules this project wants to show. Rejected. Its password hasher can still be reused on its own (see Decision).
- **Credential as an Infrastructure-only persistence type.** It keeps the domain smallest, but the lockout policy would then live in Application services or in Infrastructure, where it is harder to test in isolation and easier to bypass. Rejected.
- **`UserCredential` as a subtype of `User`.** Tried briefly during implementation. A credential *belongs to* a user and is not a *kind of* user. With table-per-type, EF Core would treat it as a fourth user subtype. Rejected.

## Decision

`UserCredential` is a **separate entity in the Domain layer** (`PropertyManagement.Domain.Users`), with these properties:

1. **Ownership, not inheritance.** It does not inherit from `User` or `Entity`. It holds a `UserId`, which is both its primary key and the foreign key to `user`, as in the ER diagram. `User` has no reference to its credential.
2. **It stores only a hash.** The domain never receives a raw password. Hashing is done behind an `IPasswordHasher` interface in Application, implemented in Infrastructure (for example with ASP.NET Core's `PasswordHasher<T>`). This is planned for M1 Week 3.
3. **The lockout policy lives inside the entity**, behind methods that express intent. Setters are private:
   - `RecordFailedLogin(now)` counts a failure. At **3** failures it locks the account for **2 hours** and resets the counter, so the user gets 3 fresh attempts once the lock expires. Failures during an active lock are ignored and do not extend it.
   - `RecordSuccessfulLogin(now)` resets the counter, clears the lockout, and records `LastLogin`.
   - `ResetPasswordHash(hash)` sets a new hash and clears the counter and the lockout. It keeps `LastLogin`, which is history.
   - `IsLockedOut(now)` reports whether a lock is active.
4. **Time is passed in.** Time-dependent methods take a `DateTimeOffset now` parameter. The domain never reads the system clock. The Application layer supplies the time from `TimeProvider`.
5. **The Application layer orchestrates the login.** It loads the credential, checks `IsLockedOut(now)` *before* verifying the password, verifies the hash through `IPasswordHasher`, and then calls the matching `Record...` method.

The policy values (3 attempts, 2 hours) are public constants on the entity, `MaxFailedAttempts` and `LockoutDuration`.

## Consequences

### Easier

- `User` stays focused on profile rules. Authentication changes do not touch it.
- The whole lockout policy is unit-tested without a database, a clock, or a web host. The tests cover the limit, the lock window, failures during a lock, expiry, success, and password reset.
- Callers cannot bypass the policy. There is no public way to set the counter or the lockout directly.
- The hashing algorithm can change in Infrastructure without any change to the domain.

### Harder

- Login touches two objects: `User` (is the account active?) and `UserCredential` (is it locked, does the password match?). The Application use case must check both.
- Creating a user also means creating its credential. The two must be saved together, in one transaction.
- Every caller must supply `now`. Forgetting `TimeProvider` and passing `DateTimeOffset.UtcNow` directly still works, but it weakens testability one layer up.

### Known limits

- The policy values are constants, not configuration. Changing them needs a code change and a deployment. That is acceptable for a single building.
- Because the tests compute times from the public constants, no test fails if the values change. They are protected by review only.
- A successful login is not refused by the entity itself while the account is locked. The rule "check `IsLockedOut` first" is enforced by the Application use case and must be covered by its tests.
  - **Update (2026-12-03): resolved.** `RecordSuccessfulLogin(now)` now throws `InvalidOperationException` while the account is locked, and changes nothing. The Application use case should still check `IsLockedOut(now)` first so it can return a clear "account locked" response, but the entity no longer depends on it.
- There is no rate limiting per IP address or across accounts. That is a separate concern, for the API layer, if needed.

### To keep doing

- Keep authentication data and rules out of `User`.
- Pass time into domain methods instead of reading the clock.
- Supersede this ADR with a new one if credentials move to an external identity provider.
