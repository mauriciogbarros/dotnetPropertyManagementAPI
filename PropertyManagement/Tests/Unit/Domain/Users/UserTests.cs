using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class UserTests
{
  private const string _validFirstName = "Ada";
  private const string _validLastName = "Lovelace";
  private const string _validPhoneNumber = "+1 555 0100";
  private const string _validEmail = "ada@example.com";

  private static readonly DateOnly _today = DateOnly
    .FromDateTime(DateTime.UtcNow);
  private static readonly DateOnly _validDateOfBirth = new(1990, 5, 17);

  private static User CreateUser
  (
    string firstName = _validFirstName,
    string lastName = _validLastName,
    DateOnly? dateOfBirth = null,
    string phoneNumber = _validPhoneNumber,
    string email = _validEmail
  ) => new TestUser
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
    User user = CreateUser();

    Assert.Equal(_validFirstName, user.FirstName);
    Assert.Equal(_validLastName, user.LastName);
    Assert.Equal(_validDateOfBirth, user.DateOfBirth);
    Assert.Equal(_validPhoneNumber, user.PhoneNumber);
    Assert.Equal(_validEmail, user.Email);
  }

  [Fact]
  public void Constructor_GeneratesNonEmptyId()
  {
    User user = CreateUser();

    Assert.NotEqual(Guid.Empty, user.Id);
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
    () => CreateUser(firstName: firstName!)
  );

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankLastName_Throws
  (
    string? lastName
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateUser(lastName: lastName!)
  );

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankPhoneNumber_Throws
  (
    string? phoneNumber
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateUser(phoneNumber: phoneNumber!)
  );

  [Fact]
  public void Constructor_WithDateOfBirthToday_Throws() =>
    Assert.Throws<ArgumentException>(() => CreateUser(dateOfBirth: _today));

  [Fact]
  public void Constructor_WithDateOfBirthInTheFuture_Throws() =>
    Assert.Throws<ArgumentException>
    (
      () => CreateUser(dateOfBirth: _today.AddDays(1))
    );

  [Fact]
  public void Constructor_WithDateOfBirthYesterday_IsAccepted()
  {
    DateOnly yesterday = _today.AddDays(-1);
    User user = CreateUser(dateOfBirth: yesterday);

    Assert.Equal(yesterday, user.DateOfBirth);
  }

  [Fact]
  public void Constructor_WithSurroundingWhitespaceInEmail_StoresTrimmedEmail()
  {
    User user = CreateUser(email: "  bob@example.com  ");
    Assert.Equal("bob@example.com", user.Email);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("bob")]
  [InlineData("bob@")]
  [InlineData("@example.com")]
  [InlineData("bob@example")]
  [InlineData("bob smith@example.com")]
  [InlineData("bob@@example.com")]
  public void Constructor_WithInvalidEmail_Throws(string? email) =>
    Assert.ThrowsAny<ArgumentException>(() => CreateUser(email: email!));

  [Fact]
  public void UpdatePersonalInfo_WithValidData_UpdatesProperties()
  {
    User user = CreateUser();
    DateOnly newDateOfBirth = new(1985, 1, 2);
    user.UpdatePersonalInfo("Grace", "Hopper", newDateOfBirth, "+1 555 0199");

    Assert.Equal("Grace", user.FirstName);
    Assert.Equal("Hopper", user.LastName);
    Assert.Equal(newDateOfBirth, user.DateOfBirth);
    Assert.Equal("+1 555 0199", user.PhoneNumber);
  }

  [Fact]
  public void UpdateEmail_WithValidEmail_UpdatesEmail()
  {
    User user = CreateUser();
    user.UpdateEmail("grace@example.com");

    Assert.Equal("grace@example.com", user.Email);
  }

  [Fact]
  public void UpdateEmail_WithInvalidEmail_ThrowsAndKeepsPreviousEmail()
  {
    User user = CreateUser();

    Assert.Throws<ArgumentException>(() => user.UpdateEmail("not-an-email"));
    Assert.Equal(_validEmail, user.Email);
  }

  [Fact]
  public void NewUser_IsActive()
  {
    User user = CreateUser();

    Assert.True(user.IsActive);
  }

  [Fact]
  public void Deactivate_SetsIsActiveToFalse()
  {
    User user = CreateUser();
    user.Deactivate();

    Assert.False(user.IsActive);
  }

  [Fact]
  public void Activate_AfterDeactivate_SetsIsActiveToTrue()
  {
    User user = CreateUser();
    user.Deactivate();
    user.Activate();

    Assert.True(user.IsActive);
  }
}

file sealed class TestUser
(
  string firstName,
  string lastName,
  DateOnly dateOfBirth,
  string phoneNumber,
  string email
) : User
(
  firstName,
  lastName,
  dateOfBirth,
  phoneNumber,
  email
);
