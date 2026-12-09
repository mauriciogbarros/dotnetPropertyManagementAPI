using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class UserTests
{
  private const string _validFirstName = "Ada";
  private const string _validLastName = "Lovelace";
  private const string _validPhoneNumber = "+1 555 0100";
  private const string _validEmail = "ada@example.com";
  private static readonly DateOnly _today = new(2026, 12, 7);
  private static readonly DateOnly _validDateOfBirth = new(1990, 5, 17);

  private static TestUser CreateUser
  (
    string firstName = _validFirstName,
    string lastName = _validLastName,
    string phoneNumber = _validPhoneNumber,
    string email = _validEmail,
    DateOnly? dateOfBirth = null
  ) => new TestUser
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
    TestUser user = CreateUser();

    Assert.Equal(_validFirstName, user.FirstName);
    Assert.Equal(_validLastName, user.LastName);
    Assert.Equal(_validPhoneNumber, user.PhoneNumber);
    Assert.Equal(_validEmail, user.Email);
    Assert.Equal(_validDateOfBirth, user.DateOfBirth);
  }

  [Fact]
  public void Constructor_GeneratesNonEmptyId()
  {
    TestUser user = CreateUser();

    Assert.NotEqual(Guid.Empty, user.Id);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankFirstName_Throws(string? firstName)
    => Assert.ThrowsAny<ArgumentException>
    (
      () => CreateUser(firstName: firstName!)
    );

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankLastName_Throws(string? lastName)
    => Assert.ThrowsAny<ArgumentException>
    (
      () => CreateUser(lastName: lastName!)
    );

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankPhoneNumber_Throws(string? phoneNumber)
    => Assert.ThrowsAny<ArgumentException>
    (
      () => CreateUser(phoneNumber: phoneNumber!)
    );

  [Fact]
  public void Constructor_WhenTurning18Tomorrow_Throws()
    => Assert.Throws<ArgumentException>
    (
      () => CreateUser
        (
          dateOfBirth: _today.AddYears(-18).AddDays(1)
        )
    );

  [Fact]
  public void Constructor_WhenTurning18Today_IsAccepted()
  {
    TestUser user = CreateUser(dateOfBirth: _today.AddYears(-18));

    Assert.Equal(_today.AddYears(-18), user.DateOfBirth);
  }

  [Fact]
  public void Constructor_WithSurroundingWhitespaceInEmail_StoresTrimmedEmail()
  {
    TestUser user = CreateUser(email: "  bob@example.com  ");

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
    TestUser user = CreateUser();
    DateOnly newDateOfBirth = new(1985, 1, 2);
    user.UpdatePersonalInfo
    (
      _today,
      "Grace",
      "Hopper",
      "+1 555 0199",
      "grace.hopper@email.com",
      newDateOfBirth
    );

    Assert.Equal("Grace", user.FirstName);
    Assert.Equal("Hopper", user.LastName);
    Assert.Equal("+1 555 0199", user.PhoneNumber);
    Assert.Equal("grace.hopper@email.com", user.Email);
    Assert.Equal(newDateOfBirth, user.DateOfBirth);
  }

  [Fact]
  public void UpdatePersonalInfo_PartialUpdate_DoesNotChangeOtherProperties()
  {
    TestUser user = CreateUser();
    user.UpdatePersonalInfo
    (
      _today,
      "Grace",
      "Hopper"
    );

    Assert.Equal("Grace", user.FirstName);
    Assert.Equal("Hopper", user.LastName);
    Assert.Equal(_validPhoneNumber, user.PhoneNumber);
    Assert.Equal(_validEmail, user.Email);
    Assert.Equal(_validDateOfBirth, user.DateOfBirth);
  }

  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  public void UpdatePersonalInfo_WithBlankFirstName_Throws
  (
    string? firstName
  )
  {
    TestUser user = CreateUser();
    Assert.ThrowsAny<ArgumentException>
    (
      () => user.UpdatePersonalInfo(_today, firstName: firstName)
    );
  }

  [Fact]
  public void UpdatePersonalInfo_WithInvalidEmail_ThrowsAndKeepsPreviousEmail()
  {
    TestUser user = CreateUser();

    Assert.Throws<ArgumentException>
    (
      () => user.UpdatePersonalInfo(_today, email: "not-an-email")
    );
    Assert.Equal(_validEmail, user.Email);
  }

  [Fact]
  public void UpdatePersonalInfo_WhenInactive_Throws()
  {
    TestUser user = CreateUser();
    user.CallDeactivate();

    Assert.Throws<InvalidOperationException>
    (
      () => user.UpdatePersonalInfo(_today, firstName: "Grace")
    );
    Assert.Equal(_validFirstName, user.FirstName);
  }

  [Fact]
  public void UpdatePersonalInfo_WithAgeUnder18_Throws()
  {
    TestUser user = CreateUser();
    Assert.ThrowsAny<ArgumentException>
    (
      () => user.UpdatePersonalInfo
      (
        _today, dateOfBirth: _today.AddYears(-18).AddDays(1)
      )
    );
    Assert.Equal(_validDateOfBirth, user.DateOfBirth);
  }

  [Fact]
  public void NewUser_IsActive()
  {
    TestUser user = CreateUser();

    Assert.True(user.IsActive);
  }

  [Fact]
  public void Deactivate_SetsIsActiveToFalse()
  {
    TestUser user = CreateUser();
    user.CallDeactivate();

    Assert.False(user.IsActive);
  }

  [Fact]
  public void Activate_AfterDeactivate_SetsIsActiveToTrue()
  {
    TestUser user = CreateUser();
    user.CallDeactivate();
    user.CallActivate();

    Assert.True(user.IsActive);
  }

  private sealed class TestUser
  (
    string firstName,
    string lastName,
    string phoneNumber,
    string email,
    DateOnly dateOfBirth,
    DateOnly today
  ) : User(firstName, lastName, phoneNumber, email, dateOfBirth, today)
  {
    public void CallActivate() => Activate();
    public void CallDeactivate() => Deactivate();
  }
}
