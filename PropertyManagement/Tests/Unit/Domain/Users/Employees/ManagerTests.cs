using PropertyManagement.Backend.Domain.Users;
using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class ManagerTests
{
  private const string _validFirstName = "Ada";
  private const string _validLastName = "Lovelace";
  private const string _validPhoneNumber = "+1 555 0100";
  private const string _validEmail = "ada@example.com";
  private static readonly DateOnly _validDateOfBirth = new(1990, 5, 17);
  private static readonly DateOnly _today = new(2026, 12, 7);
  private static readonly Guid _validHiredBy = Guid.CreateVersion7();
  private const string _validEmergencyContactName = "Warren Buffet";
  private const string _validEmergencyContactPhoneNumber = "+1 444 0002";
  private static readonly Guid _validActorId = Guid.CreateVersion7();
  private static readonly EmergencyContact _validEmergencyContact =
    new(_validEmergencyContactName, _validEmergencyContactPhoneNumber);

  private static Manager CreateManager
  (
    Guid? hiredBy = null,
    DateOnly? hireDate = null
  ) => new
  (
    _validFirstName,
    _validLastName,
    _validPhoneNumber,
    _validEmail,
    _validDateOfBirth,
    _today,
    hiredBy ?? _validHiredBy,
    hireDate,
    _validEmergencyContact
  );

  private static Manager CreatePendingTerminationManager
  (
    DateOnly? terminationDate = null
  )
  {
    Manager manager = CreateManager();
    manager.InitiateTermination
    (
      terminationDate ?? _today.AddDays(14),
      _today,
      _validActorId
    );
    return manager;
  }

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    DateOnly hireDate = _today.AddDays(7);
    Manager manager = CreateManager(hireDate: hireDate);

    Assert.Equal(_validFirstName, manager.FirstName);
    Assert.Equal(_validHiredBy, manager.HiredBy);
    Assert.Equal(hireDate, manager.HireDate);
    Assert.Equal(_validEmergencyContact, manager.EmergencyContact);
    Assert.Equal(EmploymentStatus.Active, manager.Status);
    Assert.Null(manager.TerminationDate);
    Assert.True(manager.IsActive);
  }

  [Fact]
  public void Constructor_WithEmptyHiredBy_Throws()
  {
    Assert.Throws<ArgumentException>
    (
      () => CreateManager(hiredBy: Guid.Empty)
    );
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTermination_TerminatesAndDeactivates()
  {
    Manager manager = CreatePendingTerminationManager();
    manager.FinalizeTermination(_today, _validActorId);

    Assert.Equal(EmploymentStatus.Terminated, manager.Status);
    Assert.False(manager.IsActive);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_Throws()
  {
    Manager manager = CreateManager();

    Assert.Throws<InvalidOperationException>
    (
      () => manager.FinalizeTermination(_today, _validActorId)
    );
    Assert.Equal(EmploymentStatus.Active, manager.Status);
    Assert.True(manager.IsActive);
  }
}
