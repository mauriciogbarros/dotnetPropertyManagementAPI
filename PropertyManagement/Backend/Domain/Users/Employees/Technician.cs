namespace PropertyManagement.Backend.Domain.Users.Employees;

public sealed class Technician : Employee
{
  // Used by EF Core when loading from the database.
  private Technician() { }

  public Technician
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
  ) : base
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth,
    today,
    hiredBy,
    hireDate,
    hourlyWage,
    emergencyContact
  )
  { }

  public void FinalizeTermination
  (
    DateOnly today,
    Guid finalizedBy,
    int unresolvedAssignedTicketCount
  )
  {
    ArgumentOutOfRangeException.ThrowIfNegative
    (
      unresolvedAssignedTicketCount
    );
    if (unresolvedAssignedTicketCount > 0) throw new InvalidOperationException
    (
      "Technician can only be terminated with no unresolved assigned maintenance tickets."
    );
    FinalizeTerminationCore(today, finalizedBy);
  }

  public bool IsAssignable => Status == EmploymentStatus.Active;
}
