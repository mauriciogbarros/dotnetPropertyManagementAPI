using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class UserCredentialTests
{
  private static UserCredential CreateUserCredential() =>
    new(UserTestData.UserId, UserTestData.PasswordHash);

  private static void RecordFailedLogins
  (
    UserCredential userCredential,
    int count
  )
  {
    for (int i = 0; i < count; i++) userCredential.RecordFailedLogin(UserTestData.Now);
  }

  // Locked out at UserTestData.Now, until UserTestData.LockoutEnd.
  private static UserCredential CreateLockedOutUserCredential()
  {
    UserCredential userCredential = CreateUserCredential();
    RecordFailedLogins(userCredential, UserCredential.MaxFailedAttempts);
    return userCredential;
  }

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    UserCredential userCredential = CreateUserCredential();

    Assert.Equal(UserTestData.UserId, userCredential.UserId);
    Assert.Equal(UserTestData.PasswordHash, userCredential.PasswordHash);
    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Null(userCredential.LastLogin);
  }

  [Fact]
  public void Constructor_WithEmptyUserId_Throws() => Assert.Throws<ArgumentException>
  (
    () => new UserCredential(Guid.Empty, UserTestData.PasswordHash)
  );

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankPasswordHash_Throws
  (
    string? passwordHash
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => new UserCredential(UserTestData.UserId, passwordHash!)
  );

  [Fact]
  public void IsLockedOut_AfterConstructor_NotLockedOut()
  {
    UserCredential userCredential = CreateUserCredential();

    Assert.False(userCredential.IsLockedOut(UserTestData.Now));
  }

  [Fact]
  public void RecordFailedLogin_BelowLimit_IncrementsFailedAttempt()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(UserTestData.Now);

    Assert.Equal(1, userCredential.FailedAttempts);
  }

  [Fact]
  public void RecordFailedLogin_OneBelowLimit_NotLocked()
  {
    UserCredential userCredential = CreateUserCredential();
    RecordFailedLogins(userCredential, UserCredential.MaxFailedAttempts - 1);

    Assert.False(userCredential.IsLockedOut(UserTestData.Now));
  }

  [Fact]
  public void RecordFailedLogin_ReachesLimit_LocksAndResetsFailedAttempts()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();

    Assert.True(userCredential.IsLockedOut(UserTestData.Now));
    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Equal(UserTestData.LockoutEnd, userCredential.LockoutEnd);
  }

  [Fact]
  public void IsLockedOut_BeforeLockoutEnd_IsLockedOut()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();

    Assert.True(userCredential.IsLockedOut(UserTestData.BeforeLockoutEnd));
  }

  [Fact]
  public void IsLockedOut_AfterLockoutEnd_IsNotLockedOut()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();

    Assert.False(userCredential.IsLockedOut(UserTestData.AfterLockoutEnd));
  }

  [Fact]
  public void RecordFailedLogin_DuringLockout_IsIgnored()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.RecordFailedLogin(UserTestData.BeforeLockoutEnd);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Equal(UserTestData.LockoutEnd, userCredential.LockoutEnd);
  }

  [Fact]
  public void RecordFailedLogin_SingleFailureAfterLockoutEnd_DoesNotLockOut()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.RecordFailedLogin(UserTestData.AfterLockoutEnd);

    Assert.False(userCredential.IsLockedOut(UserTestData.AfterLockoutEnd));
  }

  [Fact]
  public void ResetPasswordHash_WhileLockedOut_SetsHashAndClearsLockout()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.ResetPasswordHash(UserTestData.ResetPasswordHash);

    Assert.Equal(UserTestData.ResetPasswordHash, userCredential.PasswordHash);
    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
  }

  [Fact]
  public void ResetPasswordHash_KeepsLastLogin()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordSuccessfulLogin(UserTestData.Now);
    userCredential.ResetPasswordHash(UserTestData.ResetPasswordHash);

    Assert.Equal(UserTestData.Now, userCredential.LastLogin);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void ResetPasswordHash_BlankHash_ThrowsAndKeepsPreviousHash
  (
    string? resetPasswordHash
  )
  {
    UserCredential userCredential = CreateUserCredential();

    Assert.ThrowsAny<ArgumentException>
    (
      () => userCredential.ResetPasswordHash(resetPasswordHash!)
    );
    Assert.Equal(UserTestData.PasswordHash, userCredential.PasswordHash);
  }

  [Fact]
  public void RecordSuccessfulLogin_AfterLockoutEnd_SetsPropertiesCorrectly()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.RecordFailedLogin(UserTestData.AfterLockoutEnd);
    userCredential.RecordSuccessfulLogin(UserTestData.AfterLockoutEnd);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Equal(UserTestData.AfterLockoutEnd, userCredential.LastLogin);
  }

  [Fact]
  public void RecordSuccessfulLogin_BelowLimit_SetsPropertiesCorrectly()
  {
    UserCredential userCredential = CreateUserCredential();
    RecordFailedLogins(userCredential, UserCredential.MaxFailedAttempts - 1);
    userCredential.RecordSuccessfulLogin(UserTestData.Now);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Equal(UserTestData.Now, userCredential.LastLogin);
  }

  [Fact]
  public void RecordSuccessfulLogin_WhileLockedOut_ThrowsAndKeepsLastLogin()
  {
    UserCredential userCredential = CreateUserCredential();
    DateTimeOffset earlierLogin = UserTestData.Now.AddHours(-1);
    userCredential.RecordSuccessfulLogin(earlierLogin);
    RecordFailedLogins(userCredential, UserCredential.MaxFailedAttempts);

    Assert.Throws<InvalidOperationException>
    (
      () => userCredential.RecordSuccessfulLogin(UserTestData.Now)
    );
    Assert.Equal(earlierLogin, userCredential.LastLogin);
    Assert.Equal(UserTestData.LockoutEnd, userCredential.LockoutEnd);
  }
}
