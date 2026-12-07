using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class AdminTests
{
  private const string _validFirstName = "Ada";
  private const string _validLastName = "Lovelace";
  private const string _validPhoneNumber = "+1 555 0100";
  private const string _validEmail = "ada@example.com";
  private static readonly DateOnly _validDateOfBirth = new(1815, 12, 10);
  private static readonly DateOnly _today = new(2026, 12, 7);

  private static Admin CreateAdmin
  (
    string firstName = _validFirstName,
    string lastName = _validLastName,
    string phoneNumber = _validPhoneNumber,
    string email = _validEmail,
    DateOnly? dateOfBirth = null
  ) => new
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth ?? _validDateOfBirth,
    _today
  );

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    Admin admin = CreateAdmin();

    Assert.Equal(_validFirstName, admin.FirstName);
    Assert.Equal(_validLastName, admin.LastName);
    Assert.Equal(_validDateOfBirth, admin.DateOfBirth);
    Assert.Equal(_validPhoneNumber, admin.PhoneNumber);
    Assert.Equal(_validEmail, admin.Email);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankFirstName_Throws(string? firstName) =>
    Assert.ThrowsAny<ArgumentException>
    (
      () => CreateAdmin(firstName: firstName!)
    );
}
