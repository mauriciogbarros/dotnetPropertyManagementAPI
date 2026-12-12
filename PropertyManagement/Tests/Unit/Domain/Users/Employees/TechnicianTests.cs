using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class TechnicianTests
{
  private static Technician CreateTechnician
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

  private static Technician CreatePendingTerminationTechnician
  (
    DateOnly? terminationDate = null
  )
  {
    Technician technician = CreateTechnician();
    technician.InitiateTermination
    (
      terminationDate ?? UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );
    return technician;
  }

  private static Technician CreateTerminatedTechnician()
  {
    Technician technician = CreatePendingTerminationTechnician
    (
      UserTestData.Today
    );
    technician.FinalizeTermination(UserTestData.Today, UserTestData.ActorId, 0);
    return technician;
  }

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(7);
    Technician technician = CreateTechnician(hireDate: hireDate);

    Assert.Equal(UserTestData.FirstName, technician.FirstName);
    Assert.Equal(UserTestData.HiredBy, technician.HiredBy);
    Assert.Equal(hireDate, technician.HireDate);
    Assert.Equal(UserTestData.EmergencyContact, technician.EmergencyContact);
    Assert.Equal(EmploymentStatus.Active, technician.Status);
    Assert.Null(technician.TerminationDate);
    Assert.True(technician.IsActive);
    Assert.Null(technician.TerminatedBy);
  }

  [Fact]
  public void Constructor_WithEmptyHiredBy_Throws()
  {
    Assert.Throws<ArgumentException>
    (
      () => CreateTechnician(hiredBy: Guid.Empty)
    );
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTerminationWithNoUnresolvedTickets_TerminatesAndDeactivates()
  {
    Technician technician = CreatePendingTerminationTechnician();
    technician.FinalizeTermination(UserTestData.Today, UserTestData.ActorId, 0);

    Assert.Equal(EmploymentStatus.Terminated, technician.Status);
    Assert.False(technician.IsActive);
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTerminationWithOneUnresolvedTicket_ThrowsAndKeepsState()
  {
    Technician technician = CreatePendingTerminationTechnician();
    Assert.Throws<InvalidOperationException>
    (
      () => technician.FinalizeTermination
      (
        UserTestData.Today, UserTestData.OtherActorId, 1
      )
    );

    AssertStillPendingTermination(technician);
  }

  [Fact]
  public void FinalizeTermination_WithNegativeCount_ThrowsAndKeepsState()
  {
    Technician technician = CreatePendingTerminationTechnician();
    Assert.Throws<ArgumentOutOfRangeException>
    (
      () => technician.FinalizeTermination
      (
        UserTestData.Today, UserTestData.OtherActorId, -1
      )
    );

    AssertStillPendingTermination(technician);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_ThrowsAndKeepsState()
  {
    Technician technician = CreateTechnician();

    Assert.Throws<InvalidOperationException>
    (
      () => technician.FinalizeTermination
      (
        UserTestData.Today, UserTestData.ActorId, 0
      )
    );
    Assert.Equal(EmploymentStatus.Active, technician.Status);
    Assert.Null(technician.TerminatedBy);
    Assert.True(technician.IsActive);
  }

  [Fact]
  public void IsAssignable_WhenActive_IsTrue()
  {
    Technician technician = CreateTechnician();

    Assert.True(technician.IsAssignable);
  }

  [Fact]
  public void IsAssignable_WhenPendingTermination_IsFalse()
  {
    Technician technician = CreatePendingTerminationTechnician();

    Assert.False(technician.IsAssignable);
  }

  [Fact]
  public void IsAssignable_WhenTerminated_IsFalse()
  {
    Technician technician = CreateTerminatedTechnician();

    Assert.False(technician.IsAssignable);
  }

  [Fact]
  public void IsAssignable_AfterCancelTermination_IsTrue()
  {
    Technician technician = CreatePendingTerminationTechnician();
    technician.CancelTermination(UserTestData.ActorId);

    Assert.True(technician.IsAssignable);
  }

  [Fact]
  public void IsAssignable_AfterRehire_IsTrue()
  {
    Technician technician = CreateTerminatedTechnician();
    technician.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.ActorId,
      UserTestData.RehireDate,
      UserTestData.HourlyWage
    );

    Assert.True(technician.IsAssignable);
  }

  private static void AssertStillPendingTermination(Technician technician)
  {
    Assert.Equal(EmploymentStatus.PendingTermination, technician.Status);
    Assert.Equal(UserTestData.ActorId, technician.TerminatedBy);
    Assert.Equal(UserTestData.TerminationDate, technician.TerminationDate);
    Assert.True(technician.IsActive);
  }
}
