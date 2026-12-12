using PropertyManagement.Backend.Domain.Users;
using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class EmployeeTests
{
  private static TestEmployee CreateEmployee
  (
    string firstName = UserTestData.FirstName,
    Guid? hiredBy = null,
    DateOnly? hireDate = null,
    EmergencyContact? emergencyContact = null
  ) => new
  (
    firstName,
    UserTestData.LastName,
    UserTestData.PhoneNumber,
    UserTestData.Email,
    UserTestData.DateOfBirth,
    UserTestData.Today,
    hiredBy ?? UserTestData.HiredBy,
    hireDate,
    UserTestData.HourlyWage,
    emergencyContact ?? UserTestData.EmergencyContact
  );

  private static TestEmployee CreatePendingTerminationEmployee
  (
    DateOnly? terminationDate = null
  )
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination
    (
      terminationDate ?? UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );
    return employee;
  }

  private static TestEmployee CreateTerminatedEmployee()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(UserTestData.Today);
    employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId);
    return employee;
  }

  private static void AssertActiveWithoutTermination(Employee employee)
  {
    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.True(employee.IsActive);
    Assert.Null(employee.TerminationDate);
    Assert.Null(employee.TerminatedBy);
  }

  private static void AssertPendingTermination
  (
    Employee employee,
    DateOnly terminationDate
  )
  {
    Assert.Equal(EmploymentStatus.PendingTermination, employee.Status);
    Assert.True(employee.IsActive);
    Assert.Equal(terminationDate, employee.TerminationDate);
    Assert.Equal(UserTestData.ActorId, employee.TerminatedBy);
  }

  // Matches CreateTerminatedEmployee: terminated on UserTestData.Today by UserTestData.ActorId.
  private static void AssertTerminated(Employee employee)
  {
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.False(employee.IsActive);
    Assert.Equal(UserTestData.Today, employee.TerminationDate);
    Assert.Equal(UserTestData.ActorId, employee.TerminatedBy);
  }

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(7);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);

    Assert.Equal(UserTestData.FirstName, employee.FirstName);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
    Assert.Equal(hireDate, employee.HireDate);
    Assert.Equal(UserTestData.EmergencyContact, employee.EmergencyContact);
    AssertActiveWithoutTermination(employee);
    Assert.Equal
    (
      UserTestData.HourlyWage, employee.GetWageOn(hireDate)?.HourlyWage
    );
  }

  [Fact]
  public void Constructor_WithoutHireDate_UsesToday()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Equal(UserTestData.Today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today);

    Assert.Equal(UserTestData.Today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateYesterday_Throws()
    => Assert.Throws<ArgumentException>
    (
      () => CreateEmployee(hireDate: UserTestData.Today.AddDays(-1))
    );

  [Fact]
  public void Constructor_WithEmptyHiredBy_Throws()
    => Assert.Throws<ArgumentException>
    (
      () => CreateEmployee(hiredBy: Guid.Empty)
    );

  [Fact]
  public void Constructor_WithNullEmergencyContact_Throws()
    => Assert.Throws<ArgumentNullException>
    (
      () => new TestEmployee
      (
        UserTestData.FirstName,
        UserTestData.LastName,
        UserTestData.PhoneNumber,
        UserTestData.Email,
        UserTestData.DateOfBirth,
        UserTestData.Today,
        UserTestData.HiredBy,
        null,
        UserTestData.HourlyWage,
        null!
      )
    );

  [Fact]
  public void Constructor_WithValidData_CreatesOpenFirstWageFromHireDate()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(7);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal
    (
      new Wage(UserTestData.HourlyWage, hireDate, null, UserTestData.HiredBy, null),
      wage
    );
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankFirstName_Throws
  (
    string? firstName
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateEmployee(firstName: firstName!)
  );

  [Fact]
  public void UpdateEmergencyContact_WithValidEmergencyContact_UpdatesCorrectly()
  {
    TestEmployee employee = CreateEmployee();
    employee.UpdateEmergencyContact(UserTestData.OtherEmergencyContact);

    Assert.Equal(UserTestData.OtherEmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WithNull_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentNullException>
    (
      () => employee.UpdateEmergencyContact(null!)
    );
    Assert.Equal(UserTestData.EmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WhenInactive_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.UpdateEmergencyContact(UserTestData.OtherEmergencyContact)
    );
    Assert.Equal(UserTestData.EmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void GetWageOn_OnFirstDay_ReturnsWage()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today);

    Assert.Equal
    (
      UserTestData.HourlyWage,
      employee.GetWageOn(UserTestData.Today)?.HourlyWage
    );
  }

  [Fact]
  public void GetWageOn_InsidePeriod_ReturnsWage()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today);

    Assert.Equal
    (
      UserTestData.HourlyWage,
      employee.GetWageOn(UserTestData.Today.AddDays(1))?.HourlyWage
    );
  }

  [Fact]
  public void GetWageOn_OnLastDay_ReturnsWage()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );

    Assert.Equal
    (
      UserTestData.HourlyWage,
      employee.GetWageOn(UserTestData.TerminationDate)?.HourlyWage
    );
  }

  [Fact]
  public void GetWageOn_DayAfterClose_ReturnsNull()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );

    Assert.Null(employee.GetWageOn(UserTestData.TerminationDate.AddDays(1)));
  }

  // Uses a closed wage: an open wage would hide a precedence bug in GetWageOn.
  [Fact]
  public void GetWageOn_DayBeforeHire_ReturnsNull()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Null(employee.GetWageOn(employee.HireDate.AddDays(-1)));
  }

  [Fact]
  public void GetWageOn_GapBetweenTerminationAndRehire_ReturnsNull()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.ActorId,
      UserTestData.RehireDate,
      UserTestData.OtherHourlyWage
    );

    Assert.Null
    (
      employee.GetWageOn(UserTestData.TerminationDate.AddDays(1))
    );
    Assert.Null(employee.GetWageOn(UserTestData.RehireDate.AddDays(-1)));
  }

  [Fact]
  public void InitiateTermination_WithFutureDate_SetsPendingTermination()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(UserTestData.TerminationDate, UserTestData.Today, UserTestData.ActorId);

    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(UserTestData.Today, UserTestData.Today, UserTestData.ActorId);

    Assert.Equal(UserTestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.Today.AddDays(-1),
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeHireDate_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today.AddDays(10));

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.Today.AddDays(9),
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateOnHireDate_IsAccepted()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(10);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);
    employee.InitiateTermination(hireDate, UserTestData.Today, UserTestData.ActorId);

    Assert.Equal(hireDate, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenPendingTermination_ThrowsAndKeepsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.Today.AddDays(20),
        UserTestData.Today,
        UserTestData.OtherActorId
      )
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.TerminationDate,
        UserTestData.Today,
        UserTestData.OtherActorId
      )
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void InitiateTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.TerminationDate,
        UserTestData.Today,
        Guid.Empty
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_BySelf_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.TerminationDate,
        UserTestData.Today,
        employee.Id
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenPendingTermination_RestoresActive()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CancelTermination(UserTestData.ActorId);

    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(UserTestData.ActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(UserTestData.ActorId)
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void CancelTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.CancelTermination(Guid.Empty)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void CancelTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(employee.Id)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTermination_TerminatesAndDeactivates()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(UserTestData.Today);
    employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId);

    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_BeforeTerminationDate_MovesDateToToday()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId);

    Assert.Equal(UserTestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_AfterTerminationDate_KeepsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(UserTestData.Today);
    employee.CallFinalizeTerminationCore(UserTestData.Today.AddDays(3), UserTestData.ActorId);

    Assert.Equal(UserTestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void FinalizeTermination_WhenTerminated_Throws()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId)
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, Guid.Empty)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, employee.Id)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_OnTerminationDate_ClosesWageOnTerminationDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.TerminationDate, wage.EffectiveTo);
  }

  [Fact]
  public void FinalizeTermination_BeforeTerminationDate_ClosesWageOnToday()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId);

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.Today, wage.EffectiveTo);
  }

  [Fact]
  public void FinalizeTermination_AfterTerminationDate_ClosesWageOnTerminationDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(UserTestData.Today);
    employee.CallFinalizeTerminationCore
    (
      UserTestData.Today.AddDays(3), UserTestData.ActorId
    );

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.Today, wage.EffectiveTo);
  }

  [Fact]
  public void FinalizeTermination_BeforeHireDate_ThrowsAndKeepsWageOpen()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(10);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);
    employee.InitiateTermination(hireDate, UserTestData.Today, UserTestData.ActorId);

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId)
    );
    AssertPendingTermination(employee, hireDate);
    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Null(wage.EffectiveTo);
  }

  [Fact]
  public void Rehire_WhenTerminated_ReactivatesWithNewHireData()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly newHireDate = UserTestData.Today.AddDays(7);
    employee.Rehire
    (
      newHireDate,
      UserTestData.OtherActorId,
      UserTestData.Today,
      UserTestData.HourlyWage
    );

    Assert.Equal(newHireDate, employee.HireDate);
    Assert.Equal(UserTestData.OtherActorId, employee.HiredBy);
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void Rehire_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.OtherActorId,
      UserTestData.RehireDate,
      UserTestData.HourlyWage
    );

    Assert.Equal(UserTestData.RehireDate, employee.HireDate);
  }

  [Fact]
  public void Rehire_WithHireDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        UserTestData.RehireDate.AddDays(-1),
        UserTestData.OtherActorId,
        UserTestData.RehireDate,
        UserTestData.HourlyWage
      )
    );
    AssertTerminated(employee);
    Assert.Equal(UserTestData.Today, employee.HireDate);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WithEmptyHiredBy_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        Guid.Empty,
        UserTestData.Today,
        UserTestData.HourlyWage
      )
    );
    AssertTerminated(employee);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        UserTestData.OtherActorId,
        UserTestData.Today,
        UserTestData.HourlyWage
      )
    );
    AssertActiveWithoutTermination(employee);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenPendingTermination_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        UserTestData.OtherActorId,
        UserTestData.Today,
        UserTestData.HourlyWage
      )
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void Rehire_WhenTerminated_AddsOpenWageFromRehireDate()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.OtherActorId,
      UserTestData.RehireDate,
      UserTestData.OtherHourlyWage
    );

    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.RehireDate,
        null,
        UserTestData.OtherActorId,
        null
      ),
      employee.GetWageOn(UserTestData.RehireDate)
    );
  }

  [Fact]
  public void Rehire_WhenTerminated_KeepsPreviousWageClosed()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.OtherActorId,
      UserTestData.RehireDate,
      UserTestData.OtherHourlyWage
    );

    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.Today,
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
  }

  [Fact]
  public void Rehire_OnTerminationDate_ThrowsAndAddsNoWage()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        UserTestData.OtherActorId,
        UserTestData.Today,
        UserTestData.OtherHourlyWage
      )
    );
    AssertTerminated(employee);
    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.Today, wage.EffectiveTo);
  }

  private sealed class TestEmployee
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
  ) : Employee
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
  {
    public void CallFinalizeTerminationCore(DateOnly today, Guid actorId)
      => FinalizeTerminationCore(today, actorId);
  }
}
