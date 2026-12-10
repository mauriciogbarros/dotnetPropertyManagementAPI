using PropertyManagement.Backend.Domain.Users;
using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class EmployeeTests
{
  private static TestEmployee CreateEmployee
  (
    string firstName = TestData.FirstName,
    Guid? hiredBy = null,
    DateOnly? hireDate = null,
    EmergencyContact? emergencyContact = null
  ) => new
  (
    firstName,
    TestData.LastName,
    TestData.PhoneNumber,
    TestData.Email,
    TestData.DateOfBirth,
    TestData.Today,
    hiredBy ?? TestData.HiredBy,
    hireDate,
    emergencyContact ?? TestData.EmergencyContact
  );

  private static TestEmployee CreatePendingTerminationEmployee
  (
    DateOnly? terminationDate = null
  )
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination
    (
      terminationDate ?? TestData.TerminationDate,
      TestData.Today,
      TestData.ActorId
    );
    return employee;
  }

  private static TestEmployee CreateTerminatedEmployee()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(TestData.Today);
    employee.CallFinalizeTerminationCore(TestData.Today, TestData.ActorId);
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
    Assert.Equal(TestData.ActorId, employee.TerminatedBy);
  }

  // Matches CreateTerminatedEmployee: terminated on TestData.Today by TestData.ActorId.
  private static void AssertTerminated(Employee employee)
  {
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.False(employee.IsActive);
    Assert.Equal(TestData.Today, employee.TerminationDate);
    Assert.Equal(TestData.ActorId, employee.TerminatedBy);
  }

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    DateOnly hireDate = TestData.Today.AddDays(7);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);

    Assert.Equal(TestData.FirstName, employee.FirstName);
    Assert.Equal(TestData.HiredBy, employee.HiredBy);
    Assert.Equal(hireDate, employee.HireDate);
    Assert.Equal(TestData.EmergencyContact, employee.EmergencyContact);
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void Constructor_WithoutHireDate_UsesToday()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Equal(TestData.Today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee(hireDate: TestData.Today);

    Assert.Equal(TestData.Today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateYesterday_Throws()
    => Assert.Throws<ArgumentException>
    (
      () => CreateEmployee(hireDate: TestData.Today.AddDays(-1))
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
        TestData.FirstName,
        TestData.LastName,
        TestData.PhoneNumber,
        TestData.Email,
        TestData.DateOfBirth,
        TestData.Today,
        TestData.HiredBy,
        null,
        null!
      )
    );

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
    employee.UpdateEmergencyContact(TestData.OtherEmergencyContact);

    Assert.Equal(TestData.OtherEmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WithNull_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentNullException>
    (
      () => employee.UpdateEmergencyContact(null!)
    );
    Assert.Equal(TestData.EmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WhenInactive_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.UpdateEmergencyContact(TestData.OtherEmergencyContact)
    );
    Assert.Equal(TestData.EmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void InitiateTermination_WithFutureDate_SetsPendingTermination()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(TestData.TerminationDate, TestData.Today, TestData.ActorId);

    AssertPendingTermination(employee, TestData.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(TestData.Today, TestData.Today, TestData.ActorId);

    Assert.Equal(TestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        TestData.Today.AddDays(-1),
        TestData.Today,
        TestData.ActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeHireDate_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee(hireDate: TestData.Today.AddDays(10));

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        TestData.Today.AddDays(9),
        TestData.Today,
        TestData.ActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateOnHireDate_IsAccepted()
  {
    DateOnly hireDate = TestData.Today.AddDays(10);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);
    employee.InitiateTermination(hireDate, TestData.Today, TestData.ActorId);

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
        TestData.Today.AddDays(20),
        TestData.Today,
        TestData.OtherActorId
      )
    );
    AssertPendingTermination(employee, TestData.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        TestData.TerminationDate,
        TestData.Today,
        TestData.OtherActorId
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
        TestData.TerminationDate,
        TestData.Today,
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
        TestData.TerminationDate,
        TestData.Today,
        employee.Id
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenPendingTermination_RestoresActive()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CancelTermination(TestData.ActorId);

    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(TestData.ActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(TestData.ActorId)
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
    AssertPendingTermination(employee, TestData.TerminationDate);
  }

  [Fact]
  public void CancelTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(employee.Id)
    );
    AssertPendingTermination(employee, TestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTermination_TerminatesAndDeactivates()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(TestData.Today);
    employee.CallFinalizeTerminationCore(TestData.Today, TestData.ActorId);

    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_BeforeTerminationDate_MovesDateToToday()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore(TestData.Today, TestData.ActorId);

    Assert.Equal(TestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_AfterTerminationDate_KeepsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(TestData.Today);
    employee.CallFinalizeTerminationCore(TestData.Today.AddDays(3), TestData.ActorId);

    Assert.Equal(TestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(TestData.Today, TestData.ActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void FinalizeTermination_WhenTerminated_Throws()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(TestData.Today, TestData.ActorId)
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.CallFinalizeTerminationCore(TestData.Today, Guid.Empty)
    );
    AssertPendingTermination(employee, TestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(TestData.Today, employee.Id)
    );
    AssertPendingTermination(employee, TestData.TerminationDate);
  }

  [Fact]
  public void Rehire_WhenTerminated_ReactivatesWithNewHireData()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly newHireDate = TestData.Today.AddDays(7);
    employee.Rehire(newHireDate, TestData.OtherActorId, TestData.Today);

    Assert.Equal(newHireDate, employee.HireDate);
    Assert.Equal(TestData.OtherActorId, employee.HiredBy);
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void Rehire_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire
    (
      TestData.RehireDate, TestData.OtherActorId, TestData.RehireDate
    );

    Assert.Equal(TestData.RehireDate, employee.HireDate);
  }

  [Fact]
  public void Rehire_WithHireDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        TestData.RehireDate.AddDays(-1),
        TestData.OtherActorId,
        TestData.RehireDate
      )
    );
    AssertTerminated(employee);
    Assert.Equal(TestData.Today, employee.HireDate);
    Assert.Equal(TestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WithEmptyHiredBy_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire(TestData.Today, Guid.Empty, TestData.Today)
    );
    AssertTerminated(employee);
    Assert.Equal(TestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire
      (
        TestData.Today,
        TestData.OtherActorId,
        TestData.Today
      )
    );
    AssertActiveWithoutTermination(employee);
    Assert.Equal(TestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenPendingTermination_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire
      (
        TestData.Today,
        TestData.OtherActorId,
        TestData.Today
      )
    );
    AssertPendingTermination(employee, TestData.TerminationDate);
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
    emergencyContact
  )
  {
    public void CallFinalizeTerminationCore(DateOnly today, Guid actorId)
      => FinalizeTerminationCore(today, actorId);
  }
}
