namespace PropertyManagement.Backend.Domain.Users.Employees;

public abstract class Employee : User
{
  public Guid HiredBy { get; private set; }
  public Guid? TerminatedBy { get; private set; }
  public DateOnly HireDate { get; private set; }
  public DateOnly? TerminationDate { get; private set; }
  public EmploymentStatus Status { get; private set; }
  public EmergencyContact EmergencyContact { get; private set; } = null!;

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
    EmergencyContact emergencyContact
  ) : base(firstName, lastName, phoneNumber, email, dateOfBirth, today)
  {
    ArgumentNullException.ThrowIfNull(emergencyContact);
    CheckHiredBy(hiredBy);
    HireDate = GetHireDate(hireDate, today);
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

  public void Rehire(DateOnly hireDate, Guid hiredBy, DateOnly today)
  {
    CheckHiredBy(hiredBy);
    DateOnly newHireDate = GetHireDate(hireDate, today);
    CheckEmploymentStatus(EmploymentStatus.Terminated);
    HireDate = newHireDate;
    HiredBy = hiredBy;
    Status = EmploymentStatus.Active;
    Activate();
    TerminationDate = null;
    TerminatedBy = null;
  }

  protected void FinalizeTerminationCore(DateOnly today, Guid finalizedBy)
  {
    CheckActorId(finalizedBy);
    CheckEmploymentStatus(EmploymentStatus.PendingTermination);
    if (TerminationDate > today) TerminationDate = today;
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

  private static void CheckHiredBy(Guid hiredBy)
  {
    if (hiredBy == Guid.Empty) throw new ArgumentException
    (
      "Hired-by id is required.",
      nameof(hiredBy)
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
    if (actorId == Guid.Empty)
    {
      throw new ArgumentException
      (
        "Employment status change requires an actor id.",
        nameof(actorId)
      );
    }
    if (actorId == Id)
    {
      throw new InvalidOperationException
      (
        "An employee cannot change their own employment status."
      );
    }
  }
}
