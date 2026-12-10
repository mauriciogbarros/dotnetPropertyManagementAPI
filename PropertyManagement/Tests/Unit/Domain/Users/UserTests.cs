using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class UserTests
{
  private static TestUser CreateUser
  (
    string firstName = UserTestData.FirstName,
    string lastName = UserTestData.LastName,
    string phoneNumber = UserTestData.PhoneNumber,
    string email = UserTestData.Email,
    DateOnly? dateOfBirth = null
  ) => new TestUser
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
    TestUser user = CreateUser();

    Assert.Equal(UserTestData.FirstName, user.FirstName);
    Assert.Equal(UserTestData.LastName, user.LastName);
    Assert.Equal(UserTestData.PhoneNumber, user.PhoneNumber);
    Assert.Equal(UserTestData.Email, user.Email);
    Assert.Equal(UserTestData.DateOfBirth, user.DateOfBirth);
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
          dateOfBirth: UserTestData.Today.AddYears(-18).AddDays(1)
        )
    );

  [Fact]
  public void Constructor_WhenTurning18Today_IsAccepted()
  {
    TestUser user = CreateUser(dateOfBirth: UserTestData.Today.AddYears(-18));

    Assert.Equal(UserTestData.Today.AddYears(-18), user.DateOfBirth);
  }

  [Fact]
  public void Constructor_WithSurroundingWhitespaceInEmail_StoresTrimmedEmail()
  {
    TestUser user = CreateUser(email: "  bob@example.com  ");

    Assert.Equal("bob@example.com", user.Email);
  }

  [Fact]
  public void Constructor_WithSurroundingWhitespace_StoresTrimmedValues()
  {
    TestUser user = CreateUser
    (
      firstName: "  " + UserTestData.FirstName + "  ",
      lastName: "  " + UserTestData.LastName + "  ",
      phoneNumber: "  " + UserTestData.PhoneNumber + "  "
    );

    Assert.Equal(UserTestData.FirstName, user.FirstName);
    Assert.Equal(UserTestData.LastName, user.LastName);
    Assert.Equal(UserTestData.PhoneNumber, user.PhoneNumber);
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
      UserTestData.Today,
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
      UserTestData.Today,
      "Grace",
      "Hopper"
    );

    Assert.Equal("Grace", user.FirstName);
    Assert.Equal("Hopper", user.LastName);
    Assert.Equal(UserTestData.PhoneNumber, user.PhoneNumber);
    Assert.Equal(UserTestData.Email, user.Email);
    Assert.Equal(UserTestData.DateOfBirth, user.DateOfBirth);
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
      () => user.UpdatePersonalInfo(UserTestData.Today, firstName: firstName)
    );
  }

  [Fact]
  public void UpdatePersonalInfo_WithInvalidEmail_ThrowsAndKeepsPreviousEmail()
  {
    TestUser user = CreateUser();

    Assert.Throws<ArgumentException>
    (
      () => user.UpdatePersonalInfo(UserTestData.Today, email: "not-an-email")
    );
    Assert.Equal(UserTestData.Email, user.Email);
  }

  [Fact]
  public void UpdatePersonalInfo_WithOneInvalidValue_ChangesNothing()
  {
    TestUser user = CreateUser();

    Assert.Throws<ArgumentException>
    (
      () => user.UpdatePersonalInfo
      (
        UserTestData.Today,
        firstName: "Grace",
        email: "not-an-email",
        dateOfBirth: new DateOnly(1985, 1, 2)
      )
    );
    Assert.Equal(UserTestData.FirstName, user.FirstName);
    Assert.Equal(UserTestData.Email, user.Email);
    Assert.Equal(UserTestData.DateOfBirth, user.DateOfBirth);
  }

  [Fact]
  public void UpdatePersonalInfo_WithSurroundingWhitespace_StoresTrimmedValues()
  {
    TestUser user = CreateUser();
    user.UpdatePersonalInfo
    (
      UserTestData.Today,
      firstName: "  Grace  ",
      lastName: "  Hopper  ",
      phoneNumber: "  +1 555 0199  "
    );

    Assert.Equal("Grace", user.FirstName);
    Assert.Equal("Hopper", user.LastName);
    Assert.Equal("+1 555 0199", user.PhoneNumber);
  }

  [Fact]
  public void UpdatePersonalInfo_WhenInactive_Throws()
  {
    TestUser user = CreateUser();
    user.CallDeactivate();

    Assert.Throws<InvalidOperationException>
    (
      () => user.UpdatePersonalInfo(UserTestData.Today, firstName: "Grace")
    );
    Assert.Equal(UserTestData.FirstName, user.FirstName);
  }

  [Fact]
  public void UpdatePersonalInfo_WithAgeUnder18_Throws()
  {
    TestUser user = CreateUser();
    Assert.ThrowsAny<ArgumentException>
    (
      () => user.UpdatePersonalInfo
      (
        UserTestData.Today, dateOfBirth: UserTestData.Today.AddYears(-18).AddDays(1)
      )
    );
    Assert.Equal(UserTestData.DateOfBirth, user.DateOfBirth);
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
