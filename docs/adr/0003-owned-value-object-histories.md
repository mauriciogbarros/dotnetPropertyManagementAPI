# ADR 0003: Wage and rate histories as owned value objects

**Status:** Accepted
**Date:** 2026-12-07
**Related:** [ADR 0001](0001-clean-architecture-with-enforced-layers.md), [Design.md, entities](../Design.md#31-people-and-access), [Design.md, ER diagram](../Design.md#41-people-and-access), [Design.md, decision log](../Design.md#8-decision-log)

## Context

Design.md section 8 had a general rule: *"Every kind of history (tickets, tenancies, payments, rates, wages, events) is its own entity pointing at its owner, never a list inside another entity."* Following it, the ER diagram gave `wage_history` and `unit_rate_history` their own `id` primary key.

While designing `Employee` (M1, session 6), the question came up whether a wage entry really needs an identity of its own. The same question applies to a unit's listed rate, which has the same shape.

The forces at play:

- **Nothing refers to a single entry.** Labor cost (M5, Week 16) asks "which wage was in effect on this date?", not "give me wage row X". No other table has a foreign key to a wage or rate row.
- **Entries are defined entirely by their values.** A wage is an amount, a period, and who set it. Two entries with the same values are the same thing. That is the definition of a value object, like `EmergencyContact`.
- **The main invariant needs the whole history.** "Periods never overlap" (Design.md section 7) can only be checked by something that sees every entry. If each entry is a separate entity, that check moves to an Application service or to the database, and a caller can bypass it.
- **The history is small.** A few entries per year per employee or unit, compared with tickets, payments, and ticket events, which grow without limit and are referenced on their own.
- **Permissions.** Admins never see wages. The one exception is the initial wage they set when creating a manager account (Design.md sections 6 and 8). Loading an employee would load their wages too.

### Alternatives considered

- **Separate entity with its own `id` (the original design).** It follows the general rule and keeps `Employee` small when loaded. But it adds an identity nobody uses, and the no-overlap rule ends up outside the domain object that owns the history. Rejected for wages and rates. Still correct for tickets, payments, and events.
- **Owned collection with a surrogate key** (a hidden `id` column that EF Core manages). It works, but it adds a key that has no meaning, when the data already has a natural one. Rejected.
- **Not storing `effective_to`, deriving it from the next entry.** Overlaps become impossible by construction, and adding a wage never changes an earlier entry. But queries need the next row to know where a period ends, and a database overlap constraint needs both dates on the row. Rejected: `effective_to` is stored.
- **A sorted collection type (`SortedList`, `SortedDictionary`).** It would keep entries in date order in memory, but EF Core cannot map these types. Rejected.

## Decision

Wage and rate histories are **value objects owned by their entity**:

1. **Types.** `Wage` (owned by `Employee`) and `Rate` (owned by `Unit`) are `sealed record`s, following the value-object convention: an explicit constructor that validates, get-only properties, no `init` (a `with` expression would skip validation), and a private parameterless constructor for EF Core.
   - `Wage`: `decimal HourlyWage`, `DateOnly EffectiveFrom`, `DateOnly? EffectiveTo`, `Guid? ChangedBy`.
   - `Rate`: `decimal MonthlyRate`, `DateOnly EffectiveFrom`, `DateOnly? EffectiveTo`, `Guid ChangedBy`.
2. **No identity of their own.** The primary key is `(owner id, effective_from)`, for example `(employee_id, effective_from)`. The owner's id is not a property of the record. EF Core adds it as a shadow foreign key through `OwnsMany`, and the mapping includes it in the composite key. Because periods never overlap, `effective_from` is unique per owner.
3. **The collection.** The owner keeps a private `List<Wage>` field and exposes it as `IReadOnlyList<Wage> WageHistory` (`RateHistory` on `Unit`). EF Core fills the private field when loading. Callers can read the history but cannot add to it, so every change goes through an intent method on the owner, such as `ChangeWage(...)`.
4. **`EffectiveTo` is stored** and is `null` for the current entry. Periods are inclusive and contiguous: adding an entry sets the previous entry's `EffectiveTo` to the day before the new `EffectiveFrom`. A new entry's `EffectiveFrom` must be later than the latest existing `EffectiveFrom`.
5. **Closing an entry replaces it.** A record with get-only properties cannot be changed, and `with` is not used. The owner replaces the previous entry with a new instance, for example through a method on the record that returns a closed copy (`ClosedOn(date)`).
6. **The current entry is found by date, not by position.** EF Core does not guarantee the order of loaded rows, and a raise can be entered in advance with a future `EffectiveFrom`. The current wage is the entry whose period contains the date asked about, and that date is passed in (Design.md, technical conventions: time).
7. **`ChangedBy` is the manager's id** (a `Guid`), not a reference to a `Manager` object. On `Wage` it is nullable: it is empty only for the initial wage the admin sets when it creates a manager account (the first manager at installation, or a recovery when no manager is left). The system has a single admin, so an empty value is unambiguous. Rates are set by managers only, so `Rate.ChangedBy` is never empty.
8. **Creation.** An employee is created with an initial wage, so the constructor creates the first `Wage`, with `ChangedBy` set to the manager who hired the employee (`HiredBy`), or empty when the admin created the account.

The general rule in Design.md section 8 stays for histories that grow without limit or are referenced on their own (tickets, tenancies, payments, events). It will be reviewed as the model evolves.

## Consequences

### Easier

- The no-overlap rule lives in the domain, in `Employee` and `Unit`, and is unit-tested without a database.
- There is no unused identity, and the key says what makes an entry unique.
- Callers cannot add, remove, or edit entries except through the owner's methods.
- Wages and rates follow one pattern, so learning one teaches the other.

### Harder

- Loading an employee or a unit always loads its whole history. That is fine at this size, but authorization and role-specific response models must keep wages away from admins, because the data is in memory whenever an employee is loaded.
- Adding an entry changes two rows: the new one is inserted, and the previous one gets its `EffectiveTo`. Both must be saved together.
- Replacing the previous entry with an instance that has the **same key** in one `SaveChanges` call needs to be verified. EF Core is expected to turn it into an update, but this must be checked with a Testcontainers test when the mappings are written.
- The rule now has an exception, so readers of section 8 must know when each applies.

### Known limits

- A wage history can't be queried on its own across employees (for example, "all wages changed this month") without going through the owner's table mapping. That is acceptable for the planned reports, which are per employee, ticket, unit, or category.
- If a single wage or rate entry ever needs to be referenced (for example, an approval document attached to a manager's wage change, Design.md section 9), this decision should be revisited and the entry may need an identity again.

### Updates

- **Update (2026-12-08):** `Wage.ChangedBy` is no longer nullable. The admin's id is stored when the admin sets a new manager's initial wage, instead of leaving `changed_by` empty. `changed_by` (and `employee.hired_by`) are now foreign keys to `user` rather than `manager`. Decision points 1, 7 and 8 above read with `Guid ChangedBy` and "the user who hired the employee". The Application layer enforces that only a manager, or the admin for manager accounts, can set a wage.
- **Update (2026-12-10):** decisions taken before building `Wage`:
  - **Wage periods are contiguous only while employed** (changes point 4). Finalising a termination closes the open wage on the final termination date, and removes entries that start after it: they never took effect, so no labor cost changes, and append-only protects only history that took effect. A rehire adds a new entry from the new hire date, which must be after the previous termination date, so the history has a gap that matches the time the employee was away. On a date in a gap, no wage is in effect.
  - **A wage change outside hire and rehire requires an employee note.** `Wage` gains `Guid? NoteId` (changes point 1), empty for the wage set at hire and rehire, required by `Employee.ChangeWage(hourlyWage, effectiveFrom, today, changedBy, noteId)`. The wage refers to the note, not the reverse, so no wage entry needs an identity and the known limit above is not triggered. The note and the wage change are saved in one transaction by the Application layer; a foreign key guarantees the note exists.
  - **Nobody changes their own wage.** `ChangeWage` refuses `changedBy == Id` (`InvalidOperationException`), like the termination steps. A manager's wage is changed by another manager, or by the admin when no other active manager exists (checked in the Application layer).
  - **`ChangeWage` rules:** `effectiveFrom` is today or later and later than the latest existing `EffectiveFrom`; the employee must be Active (not pending termination, not terminated). `HourlyWage` is greater than 0 with at most 2 decimal places, checked in the domain so the value saved is exactly the value checked.
- **Update (2026-12-10, built):** `ChangedBy` is renamed **`SetBy`** (column `set_by`) on `Wage` and `Rate`. An entry is set once and never changed; "changed by" described the history, not the entry, and read wrongly for the first wage at hire. Decision points 1, 7 and 8 above read with `SetBy`. `Wage` is built as `Wage(hourlyWage, effectiveFrom, effectiveTo, setBy, noteId)` with `ClosedOn(effectiveTo)`; the "today or later" rule is not in `Wage` but in `Employee` (hire, rehire, `ChangeWage`), because history entries naturally start in the past and closing one must not fail.
- **Update (2026-12-11):** **termination never removes or re-closes a wage entry.** This replaces "removes entries that start after it" in the 2026-12-10 note. Removing scheduled wages at finalisation would delete rows without anyone deciding it, and the wage covering the termination date may already be closed (by the scheduled change), which `ClosedOn` refuses. Instead:
  - no wage may start after the termination date: `InitiateTermination` is refused (`InvalidOperationException`) while a wage starts after the requested termination date, and finalising early is refused while a wage starts after `today`. The person acting cancels the scheduled change first;
  - while PendingTermination, wages cannot change (already a `ChangeWage` rule), so at finalisation the open wage is the latest one and starts on or before the final termination date;
  - `FinalizeTerminationCore` only closes the single open wage on the final termination date. No open wage, or more than one, is a broken invariant and throws;
  - a scheduled wage (one that starts after today) can be cancelled while the employee is Active. Cancelling removes it and reopens the previous entry. It never took effect, so append-only, which protects history that took effect, still holds. Its exact signature and rules are decided when `ChangeWage` is built.

### To keep doing

- Use owned value objects only for histories that are small, never referenced on their own, and need a rule across all their entries.
- Find "the current entry" by date, never by position in the list.
- Write a dated "Update" note here, or supersede this ADR, if a history outgrows these conditions.
