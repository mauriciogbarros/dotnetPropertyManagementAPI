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
  private static readonly Guid _validHiredBy = Guid.CreateVersion7();
  private const string _validEmergencyContactName = "Warren Buffet";
  private const string _validEmergencyContactPhoneNumber = "+1 444 0002";
  private static readonly EmergencyContact _validEmergencyContact =
    new(_validEmergencyContactName, _validEmergencyContactPhoneNumber);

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
    employee.InitiateTermination(terminationDate ?? _today.AddDays(14), _today);
    return employee;
  }

  private static TestEmployee CreateTerminatedEmployee()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(_today);
    employee.CallFinalizeTermination(_today);
    return employee;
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
    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.Null(employee.TerminationDate);
    Assert.True(employee.IsActive);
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
    EmergencyContact otherEmergencyContact =
      new("Charlie Munger", "+1 444 0003");
    employee.UpdateEmergencyContact(otherEmergencyContact);

    Assert.Equal(otherEmergencyContact, employee.EmergencyContact);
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
      () => employee.UpdateEmergencyContact
      (
        new EmergencyContact("Charlie Munger", "+1 444 0003")
      )
    );
    Assert.Equal(_validEmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void InitiateTermination_WithFutureDate_SetsPendingTermination()
  {
    TestEmployee employee = CreateEmployee();
    DateOnly terminationDate = _today.AddDays(14);
    employee.InitiateTermination(terminationDate, _today);

    Assert.Equal(EmploymentStatus.PendingTermination, employee.Status);
    Assert.Equal(terminationDate, employee.TerminationDate);
    Assert.True(employee.IsActive);
  }

  [Fact]
  public void InitiateTermination_WithToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(_today, _today);

    Assert.Equal(_today, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination(_today.AddDays(-1), _today)
    );
    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.Null(employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeHireDate_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee(hireDate: _today.AddDays(10));

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination(_today.AddDays(9), _today)
    );
    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.Null(employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithDateOnHireDate_IsAccepted()
  {
    DateOnly hireDate = _today.AddDays(10);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);
    employee.InitiateTermination(hireDate, _today);

    Assert.Equal(hireDate, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenPendingTermination_ThrowsAndKeepsDate()
  {
    DateOnly terminationDate = _today.AddDays(14);
    TestEmployee employee = CreatePendingTerminationEmployee(terminationDate);

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination(_today.AddDays(20), _today)
    );
    Assert.Equal(EmploymentStatus.PendingTermination, employee.Status);
    Assert.Equal(terminationDate, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination(_today.AddDays(14), _today)
    );
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.Equal(_today, employee.TerminationDate);
  }

  [Fact]
  public void CancelTermination_WhenPendingTermination_SetsActiveAndClearsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CancelTermination();

    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.Null(employee.TerminationDate);
  }

  [Fact]
  public void CancelTermination_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination()
    );
    Assert.Equal(EmploymentStatus.Active, employee.Status);
  }

  [Fact]
  public void CancelTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination()
    );
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.Equal(_today, employee.TerminationDate);
    Assert.False(employee.IsActive);
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTermination_TerminatesAndDeactivates()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(_today);
    employee.CallFinalizeTermination(_today);

    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.Equal(_today, employee.TerminationDate);
    Assert.False(employee.IsActive);
  }

  [Fact]
  public void FinalizeTermination_BeforeTerminationDate_MovesDateToToday()
  {
    TestEmployee employee =
      CreatePendingTerminationEmployee(_today.AddDays(14));
    employee.CallFinalizeTermination(_today);

    Assert.Equal(_today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_AfterTerminationDate_KeepsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(_today);
    employee.CallFinalizeTermination(_today.AddDays(3));

    Assert.Equal(_today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTermination(_today)
    );
    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.True(employee.IsActive);
  }

  [Fact]
  public void FinalizeTermination_WhenTerminated_Throws()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTermination(_today)
    );
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
  }

  [Fact]
  public void Rehire_WhenTerminated_ReactivatesWithNewHireData()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly rehireToday = _today.AddDays(30);
    DateOnly newHireDate = rehireToday.AddDays(7);
    var newHiredBy = Guid.CreateVersion7();
    employee.Rehire(newHireDate, newHiredBy, rehireToday);

    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.True(employee.IsActive);
    Assert.Equal(newHireDate, employee.HireDate);
    Assert.Equal(newHiredBy, employee.HiredBy);
    Assert.Null(employee.TerminationDate);
  }

  [Fact]
  public void Rehire_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly rehireToday = _today.AddDays(30);
    employee.Rehire(rehireToday, Guid.CreateVersion7(), rehireToday);

    Assert.Equal(rehireToday, employee.HireDate);
  }

  [Fact]
  public void Rehire_WithHireDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly rehireToday = _today.AddDays(30);

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        rehireToday.AddDays(-1), Guid.CreateVersion7(), rehireToday
      )
    );
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.False(employee.IsActive);
    Assert.Equal(_today, employee.HireDate);
    Assert.Equal(_validHiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WithEmptyHiredBy_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly rehireToday = _today.AddDays(30);

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire(rehireToday, Guid.Empty, rehireToday)
    );
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.False(employee.IsActive);
    Assert.Equal(_validHiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire(_today, Guid.CreateVersion7(), _today)
    );
    Assert.Equal(_validHiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenPendingTermination_ThrowsAndKeepsState()
  {
    DateOnly terminationDate = _today.AddDays(14);
    TestEmployee employee = CreatePendingTerminationEmployee(terminationDate);

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire(_today, Guid.CreateVersion7(), _today)
    );
    Assert.Equal(EmploymentStatus.PendingTermination, employee.Status);
    Assert.Equal(terminationDate, employee.TerminationDate);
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
    public void CallFinalizeTermination(DateOnly today)
      => FinalizeTermination(today);
  }
}
