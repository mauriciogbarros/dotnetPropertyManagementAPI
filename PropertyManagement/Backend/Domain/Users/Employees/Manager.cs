namespace PropertyManagement.Backend.Domain.Users.Employees;

public sealed class Manager : Employee
{
  // Used by EF Core when loading from the database.
  private Manager() { }

  public Manager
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

  public void FinalizeTermination(DateOnly today, Guid finalizedBy)
    => FinalizeTerminationCore(today, finalizedBy);
}
