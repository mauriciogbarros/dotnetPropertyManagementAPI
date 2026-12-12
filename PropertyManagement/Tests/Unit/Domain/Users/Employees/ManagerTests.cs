using PropertyManagement.Backend.Domain.Users;
using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class ManagerTests
{
  private static Manager CreateManager
  (
    Guid? hiredBy = null,
    DateOnly? hireDate = null
  ) => new
  (
    UserTestData.FirstName,
    UserTestData.LastName,
    UserTestData.PhoneNumber,
    UserTestData.Email,
    UserTestData.DateOfBirth,
    UserTestData.Today,
    hiredBy ?? UserTestData.HiredBy,
    hireDate,
    UserTestData.HourlyWage,
    UserTestData.EmergencyContact
  );

  private static Manager CreatePendingTerminationManager
  (
    DateOnly? terminationDate = null
  )
  {
    Manager manager = CreateManager();
    manager.InitiateTermination
    (
      terminationDate ?? UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );
    return manager;
  }

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(7);
    Manager manager = CreateManager(hireDate: hireDate);

    Assert.Equal(UserTestData.FirstName, manager.FirstName);
    Assert.Equal(UserTestData.HiredBy, manager.HiredBy);
    Assert.Equal(hireDate, manager.HireDate);
    Assert.Equal(UserTestData.EmergencyContact, manager.EmergencyContact);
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
    manager.FinalizeTermination(UserTestData.Today, UserTestData.ActorId);

    Assert.Equal(EmploymentStatus.Terminated, manager.Status);
    Assert.False(manager.IsActive);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_Throws()
  {
    Manager manager = CreateManager();

    Assert.Throws<InvalidOperationException>
    (
      () => manager.FinalizeTermination(UserTestData.Today, UserTestData.ActorId)
    );
    Assert.Equal(EmploymentStatus.Active, manager.Status);
    Assert.True(manager.IsActive);
  }
}
