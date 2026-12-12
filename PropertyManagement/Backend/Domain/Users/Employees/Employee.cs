namespace PropertyManagement.Backend.Domain.Users.Employees;

public abstract class Employee : User
{
  private readonly List<Wage> _wageHistory = [];

  public Guid HiredBy { get; private set; }
  public Guid? TerminatedBy { get; private set; }
  public DateOnly HireDate { get; private set; }
  public DateOnly? TerminationDate { get; private set; }
  public EmploymentStatus Status { get; private set; }
  public EmergencyContact EmergencyContact { get; private set; } = null!;
  public IReadOnlyList<Wage> WageHistory => _wageHistory.AsReadOnly();

  // Used by EF Core when loading from the database.
  protected Employee() { }

  protected Employee
  (
    string firstName,
    string lastName,
    string phoneNumber,
    string email,
    DateOnly dateOfBirth,
    DateOnly today,
    Guid hiredBy,
    DateOnly? hireDate,
    decimal hourlyWage,
    EmergencyContact emergencyContact
  ) : base(firstName, lastName, phoneNumber, email, dateOfBirth, today)
  {
    Guard.ThrowIfEmpty(hiredBy);
    ArgumentNullException.ThrowIfNull(emergencyContact);
    HireDate = GetHireDate(hireDate, today);
    Wage wage = new(hourlyWage, HireDate, null, hiredBy, null);
    _wageHistory.Add(wage);
    EmergencyContact = emergencyContact;
    Status = EmploymentStatus.Active;
    HiredBy = hiredBy;
  }

  public void UpdateEmergencyContact(EmergencyContact emergencyContact)
  {
    ArgumentNullException.ThrowIfNull(emergencyContact);
    CheckIsActive();
    EmergencyContact = emergencyContact;
  }

  public void InitiateTermination
  (
    DateOnly terminationDate,
    DateOnly today,
    Guid initiatedBy
  )
  {
    CheckTerminationDate(terminationDate, today);
    CheckActorId(initiatedBy);
    CheckEmploymentStatus(EmploymentStatus.Active);
    Status = EmploymentStatus.PendingTermination;
    TerminationDate = terminationDate;
    TerminatedBy = initiatedBy;
  }

  public void CancelTermination(Guid cancelledBy)
  {
    CheckActorId(cancelledBy);
    CheckEmploymentStatus(EmploymentStatus.PendingTermination);
    Status = EmploymentStatus.Active;
    TerminationDate = null;
    TerminatedBy = null;
  }

  public void Rehire
  (
    DateOnly hireDate,
    Guid hiredBy,
    DateOnly today,
    decimal hourlyWage
  )
  {
    Guard.ThrowIfEmpty(hiredBy);
    CheckEmploymentStatus(EmploymentStatus.Terminated);
    DateOnly rehireDate = GetHireDate(hireDate, today);
    CheckRehireDate(rehireDate);
    Wage wage = new(hourlyWage, rehireDate, null, hiredBy, null);
    _wageHistory.Add(wage);
    HireDate = rehireDate;
    HiredBy = hiredBy;
    Status = EmploymentStatus.Active;
    Activate();
    TerminationDate = null;
    TerminatedBy = null;
  }

  public Wage? GetWageOn(DateOnly date)
  {
    return _wageHistory.FirstOrDefault
    (
      wage => wage.EffectiveFrom <= date &&
        (wage.EffectiveTo is null || date <= wage.EffectiveTo)
    );
  }

  protected void FinalizeTerminationCore(DateOnly today, Guid finalizedBy)
  {
    CheckActorId(finalizedBy);
    CheckEmploymentStatus(EmploymentStatus.PendingTermination);
    if (today < HireDate) throw new InvalidOperationException
    (
      "Termination cannot be finalised before the hire date."
    );
    int indexOpenWage = GetOpenWageIndex();
    if (indexOpenWage == -1) throw new InvalidOperationException
    (
      "No open wage found, unable to finalize termination."
    );
    if (TerminationDate > today) TerminationDate = today;
    Wage openWage = _wageHistory[indexOpenWage];
    _wageHistory[indexOpenWage] = openWage
      .ClosedOn(TerminationDate!.Value);
    Status = EmploymentStatus.Terminated;
    Deactivate();
  }

  private static DateOnly GetHireDate(DateOnly? hireDate, DateOnly today)
  {
    if (hireDate < today) throw new ArgumentException
    (
      "Hire date must be today or later.",
      nameof(hireDate)
    );
    return hireDate ?? today;
  }

  private void CheckEmploymentStatus(EmploymentStatus requiredStatus)
  {
    if (Status != requiredStatus)
    {
      throw new InvalidOperationException
      (
        $"Invalid operation: Status must be {requiredStatus}."
      );
    }
  }

  private void CheckRehireDate(DateOnly rehireDate)
  {
    if (TerminationDate is not null && rehireDate <= TerminationDate)
      throw new ArgumentException
      (
        "Rehire date must be after the termination date.",
        nameof(rehireDate)
      );
  }

  private void CheckTerminationDate
  (
    DateOnly terminationDate, DateOnly today
  )
  {
    if (terminationDate < today) throw new ArgumentException
    (
      "Termination date cannot be before today.",
      nameof(terminationDate)
    );
    if (terminationDate < HireDate) throw new ArgumentException
    (
      "Termination date cannot be before hire date.",
      nameof(terminationDate)
    );
  }

  private void CheckActorId(Guid actorId)
  {
    Guard.ThrowIfEmpty(actorId);
    if (actorId == Id)
    {
      throw new InvalidOperationException
      (
        "An employee cannot change their own employment status."
      );
    }
  }

  private int GetOpenWageIndex() => _wageHistory.FindIndex
  (
    wage => wage.EffectiveTo is null
  );
}
