using PropertyManagement.Backend.Domain.Users;
using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class EmployeeTests
{
  private const string _validFirstName = "Ada";
  private const string _validLastName = "Lovelace";
  private const string _validPhoneNumber = "+1 555 0100";
  private const string _validEmail = "ada@example.com";
  private static readonly DateOnly _validDateOfBirth = new(1990, 5, 17);
  private static readonly DateOnly _today = new(2026, 12, 7);
  private static readonly DateOnly _terminationDate = _today.AddDays(14);
  private static readonly DateOnly _rehireToday = _today.AddDays(30);
  private static readonly Guid _validHiredBy = Guid.CreateVersion7();
  private static readonly Guid _newHiredBy = Guid.CreateVersion7();
  private static readonly Guid _validActorId = Guid.CreateVersion7();
  private static readonly Guid _otherActorId = Guid.CreateVersion7();
  private const string _validEmergencyContactName = "Warren Buffet";
  private const string _validEmergencyContactPhoneNumber = "+1 444 0002";
  private static readonly EmergencyContact _validEmergencyContact =
    new(_validEmergencyContactName, _validEmergencyContactPhoneNumber);
  private static readonly EmergencyContact _otherEmergencyContact =
    new("Charlie Munger", "+1 444 0003");

  private static TestEmployee CreateEmployee
  (
    string firstName = _validFirstName,
    Guid? hiredBy = null,
    DateOnly? hireDate = null,
    EmergencyContact? emergencyContact = null
  ) => new
  (
    firstName,
    _validLastName,
    _validPhoneNumber,
    _validEmail,
    _validDateOfBirth,
    _today,
    hiredBy ?? _validHiredBy,
    hireDate,
    emergencyContact ?? _validEmergencyContact
  );

  private static TestEmployee CreatePendingTerminationEmployee
  (
    DateOnly? terminationDate = null
  )
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination
    (
      terminationDate ?? _terminationDate,
      _today,
      _validActorId
    );
    return employee;
  }

  private static TestEmployee CreateTerminatedEmployee()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(_today);
    employee.CallFinalizeTerminationCore(_today, _validActorId);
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
    Assert.Equal(_validActorId, employee.TerminatedBy);
  }

  // Matches CreateTerminatedEmployee: terminated on _today by _validActorId.
  private static void AssertTerminated(Employee employee)
  {
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.False(employee.IsActive);
    Assert.Equal(_today, employee.TerminationDate);
    Assert.Equal(_validActorId, employee.TerminatedBy);
  }

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    DateOnly hireDate = _today.AddDays(7);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);

    Assert.Equal(_validFirstName, employee.FirstName);
    Assert.Equal(_validHiredBy, employee.HiredBy);
    Assert.Equal(hireDate, employee.HireDate);
    Assert.Equal(_validEmergencyContact, employee.EmergencyContact);
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void Constructor_WithoutHireDate_UsesToday()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Equal(_today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee(hireDate: _today);

    Assert.Equal(_today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateYesterday_Throws()
    => Assert.Throws<ArgumentException>
    (
      () => CreateEmployee(hireDate: _today.AddDays(-1))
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
        _validFirstName,
        _validLastName,
        _validPhoneNumber,
        _validEmail,
        _validDateOfBirth,
        _today,
        _validHiredBy,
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
    employee.UpdateEmergencyContact(_otherEmergencyContact);

    Assert.Equal(_otherEmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WithNull_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentNullException>
    (
      () => employee.UpdateEmergencyContact(null!)
    );
    Assert.Equal(_validEmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WhenInactive_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.UpdateEmergencyContact(_otherEmergencyContact)
    );
    Assert.Equal(_validEmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void InitiateTermination_WithFutureDate_SetsPendingTermination()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(_terminationDate, _today, _validActorId);

    AssertPendingTermination(employee, _terminationDate);
  }

  [Fact]
  public void InitiateTermination_WithToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(_today, _today, _validActorId);

    Assert.Equal(_today, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        _today.AddDays(-1),
        _today,
        _validActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeHireDate_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee(hireDate: _today.AddDays(10));

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        _today.AddDays(9),
        _today,
        _validActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateOnHireDate_IsAccepted()
  {
    DateOnly hireDate = _today.AddDays(10);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);
    employee.InitiateTermination(hireDate, _today, _validActorId);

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
        _today.AddDays(20),
        _today,
        _otherActorId
      )
    );
    AssertPendingTermination(employee, _terminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        _terminationDate,
        _today,
        _otherActorId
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
        _terminationDate,
        _today,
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
        _terminationDate,
        _today,
        employee.Id
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenPendingTermination_RestoresActive()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CancelTermination(_validActorId);

    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(_validActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(_validActorId)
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
    AssertPendingTermination(employee, _terminationDate);
  }

  [Fact]
  public void CancelTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(employee.Id)
    );
    AssertPendingTermination(employee, _terminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTermination_TerminatesAndDeactivates()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(_today);
    employee.CallFinalizeTerminationCore(_today, _validActorId);

    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_BeforeTerminationDate_MovesDateToToday()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore(_today, _validActorId);

    Assert.Equal(_today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_AfterTerminationDate_KeepsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(_today);
    employee.CallFinalizeTerminationCore(_today.AddDays(3), _validActorId);

    Assert.Equal(_today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(_today, _validActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void FinalizeTermination_WhenTerminated_Throws()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(_today, _validActorId)
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.CallFinalizeTerminationCore(_today, Guid.Empty)
    );
    AssertPendingTermination(employee, _terminationDate);
  }

  [Fact]
  public void FinalizeTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(_today, employee.Id)
    );
    AssertPendingTermination(employee, _terminationDate);
  }

  [Fact]
  public void Rehire_WhenTerminated_ReactivatesWithNewHireData()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly newHireDate = _rehireToday.AddDays(7);
    employee.Rehire(newHireDate, _newHiredBy, _rehireToday);

    Assert.Equal(newHireDate, employee.HireDate);
    Assert.Equal(_newHiredBy, employee.HiredBy);
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void Rehire_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire(_rehireToday, _newHiredBy, _rehireToday);

    Assert.Equal(_rehireToday, employee.HireDate);
  }

  [Fact]
  public void Rehire_WithHireDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        _rehireToday.AddDays(-1), _newHiredBy, _rehireToday
      )
    );
    AssertTerminated(employee);
    Assert.Equal(_today, employee.HireDate);
    Assert.Equal(_validHiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WithEmptyHiredBy_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire(_rehireToday, Guid.Empty, _rehireToday)
    );
    AssertTerminated(employee);
    Assert.Equal(_validHiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire(_today, _newHiredBy, _today)
    );
    AssertActiveWithoutTermination(employee);
    Assert.Equal(_validHiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenPendingTermination_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire(_today, _newHiredBy, _today)
    );
    AssertPendingTermination(employee, _terminationDate);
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
