namespace PropertyManagement.Backend.Domain.Users.Employees;

public sealed record Wage
{
  public decimal HourlyWage { get; }
  public DateOnly EffectiveFrom { get; }
  public DateOnly? EffectiveTo { get; }
  public Guid SetBy { get; }
  public Guid? NoteId { get; }

  // Used by EF Core when loading from the database.
  private Wage() { }

  public Wage
  (
    decimal hourlyWage,
    DateOnly effectiveFrom,
    DateOnly? effectiveTo,
    Guid setBy,
    Guid? noteId
  )
  {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hourlyWage);
    if (hourlyWage != decimal.Round(hourlyWage, 2))
      throw new ArgumentException
      (
        "Wage can only have 2 decimal places.",
        nameof(hourlyWage)
      );
    if (effectiveTo is not null && effectiveTo < effectiveFrom)
      throw new ArgumentException
      (
        "Wage cannot be effective to a date prior to its start.",
        nameof(effectiveTo)
      );
    Guard.ThrowIfEmpty(setBy);
    if (noteId == Guid.Empty)
      throw new ArgumentException
      (
        "A note id is required; an empty Guid is not valid.",
        nameof(noteId)
      );
    HourlyWage = hourlyWage;
    EffectiveFrom = effectiveFrom;
    EffectiveTo = effectiveTo;
    SetBy = setBy;
    NoteId = noteId;
  }

  public Wage ClosedOn(DateOnly effectiveTo)
  {
    if (EffectiveTo is not null) throw new InvalidOperationException
    (
      "Cannot close an already closed wage."
    );
    return new Wage
    (
      HourlyWage, EffectiveFrom, effectiveTo, SetBy, NoteId
    );
  }
}
