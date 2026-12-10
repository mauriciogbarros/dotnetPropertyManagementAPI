using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class AdminTests
{
  private static Admin CreateAdmin
  (
    string firstName = UserTestData.FirstName,
    string lastName = UserTestData.LastName,
    string phoneNumber = UserTestData.PhoneNumber,
    string email = UserTestData.Email,
    DateOnly? dateOfBirth = null
  ) => new
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth ?? UserTestData.DateOfBirth,
    UserTestData.Today
  );

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    Admin admin = CreateAdmin();

    Assert.Equal(UserTestData.FirstName, admin.FirstName);
    Assert.Equal(UserTestData.LastName, admin.LastName);
    Assert.Equal(UserTestData.DateOfBirth, admin.DateOfBirth);
    Assert.Equal(UserTestData.PhoneNumber, admin.PhoneNumber);
    Assert.Equal(UserTestData.Email, admin.Email);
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
