using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class AdminTests
{
  private const string _validFirstName = "Ada";
  private const string _validLastName = "Lovelace";
  private static readonly DateOnly _validDateOfBirth = new(1815, 12, 10);
  private const string _validPhoneNumber = "+1 555 0100";
  private const string _validEmail = "ada@example.com";

  private static Admin CreateAdmin
  (
    string firstName = _validFirstName,
    string lastName = _validLastName,
    DateOnly? dateOfBirth = null,
    string phoneNumber = _validPhoneNumber,
    string email = _validEmail
  ) => new
  (
    firstName,
    lastName,
    dateOfBirth ?? _validDateOfBirth,
    phoneNumber,
    email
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
