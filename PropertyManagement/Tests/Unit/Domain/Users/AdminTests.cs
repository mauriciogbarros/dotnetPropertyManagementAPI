using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class AdminTests
{
  private static Admin CreateAdmin
  (
    string firstName = TestData.FirstName,
    string lastName = TestData.LastName,
    string phoneNumber = TestData.PhoneNumber,
    string email = TestData.Email,
    DateOnly? dateOfBirth = null
  ) => new
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth ?? TestData.DateOfBirth,
    TestData.Today
  );

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    Admin admin = CreateAdmin();

    Assert.Equal(TestData.FirstName, admin.FirstName);
    Assert.Equal(TestData.LastName, admin.LastName);
    Assert.Equal(TestData.DateOfBirth, admin.DateOfBirth);
    Assert.Equal(TestData.PhoneNumber, admin.PhoneNumber);
    Assert.Equal(TestData.Email, admin.Email);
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
