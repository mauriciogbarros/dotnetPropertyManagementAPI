using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class UserCredentialTests
{
  private static readonly Guid _userId = Guid.CreateVersion7();
  private const string _passwordHash = "Test password hash";
  private const string _resetPasswordHash = "Reset test password hash";
  private static readonly DateTimeOffset _now = new
  (
    2026, 1, 1, 10, 0, 0, TimeSpan.Zero
  );
  private static readonly DateTimeOffset _lockoutEnd =
    _now + UserCredential.LockoutDuration;
  private static readonly DateTimeOffset _beforeLockoutEnd =
    _lockoutEnd.AddMinutes(-1);
  private static readonly DateTimeOffset _afterLockoutEnd =
    _lockoutEnd.AddMinutes(1);

  private static UserCredential CreateUserCredential() =>
    new(_userId, _passwordHash);

  private static void RecordFailedLogins
  (
    UserCredential userCredential,
    int count
  )
  {
    for (int i = 0; i < count; i++) userCredential.RecordFailedLogin(_now);
  }

  // Locked out at _now, until _lockoutEnd.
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

    Assert.Equal(_userId, userCredential.UserId);
    Assert.Equal(_passwordHash, userCredential.PasswordHash);
    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Null(userCredential.LastLogin);
  }

  [Fact]
  public void Constructor_WithEmptyUserId_Throws() => Assert.Throws<ArgumentException>
  (
    () => new UserCredential(Guid.Empty, _passwordHash)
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
    () => new UserCredential(_userId, passwordHash!)
  );

  [Fact]
  public void IsLockedOut_AfterConstructor_NotLockedOut()
  {
    UserCredential userCredential = CreateUserCredential();

    Assert.False(userCredential.IsLockedOut(_now));
  }

  [Fact]
  public void RecordFailedLogin_BelowLimit_IncrementsFailedAttempt()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);

    Assert.Equal(1, userCredential.FailedAttempts);
  }

  [Fact]
  public void RecordFailedLogin_OneBelowLimit_NotLocked()
  {
    UserCredential userCredential = CreateUserCredential();
    RecordFailedLogins(userCredential, UserCredential.MaxFailedAttempts - 1);

    Assert.False(userCredential.IsLockedOut(_now));
  }

  [Fact]
  public void RecordFailedLogin_ReachesLimit_LocksAndResetsFailedAttempts()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();

    Assert.True(userCredential.IsLockedOut(_now));
    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Equal(_lockoutEnd, userCredential.LockoutEnd);
  }

  [Fact]
  public void IsLockedOut_BeforeLockoutEnd_IsLockedOut()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();

    Assert.True(userCredential.IsLockedOut(_beforeLockoutEnd));
  }

  [Fact]
  public void IsLockedOut_AfterLockoutEnd_IsNotLockedOut()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();

    Assert.False(userCredential.IsLockedOut(_afterLockoutEnd));
  }

  [Fact]
  public void RecordFailedLogin_DuringLockout_IsIgnored()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.RecordFailedLogin(_beforeLockoutEnd);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Equal(_lockoutEnd, userCredential.LockoutEnd);
  }

  [Fact]
  public void RecordFailedLogin_SingleFailureAfterLockoutEnd_DoesNotLockOut()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.RecordFailedLogin(_afterLockoutEnd);

    Assert.False(userCredential.IsLockedOut(_afterLockoutEnd));
  }

  [Fact]
  public void ResetPasswordHash_WhileLockedOut_SetsHashAndClearsLockout()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.ResetPasswordHash(_resetPasswordHash);

    Assert.Equal(_resetPasswordHash, userCredential.PasswordHash);
    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
  }

  [Fact]
  public void ResetPasswordHash_KeepsLastLogin()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordSuccessfulLogin(_now);
    userCredential.ResetPasswordHash(_resetPasswordHash);

    Assert.Equal(_now, userCredential.LastLogin);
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
    Assert.Equal(_passwordHash, userCredential.PasswordHash);
  }

  [Fact]
  public void RecordSuccessfulLogin_AfterLockoutEnd_SetsPropertiesCorrectly()
  {
    UserCredential userCredential = CreateLockedOutUserCredential();
    userCredential.RecordFailedLogin(_afterLockoutEnd);
    userCredential.RecordSuccessfulLogin(_afterLockoutEnd);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Equal(_afterLockoutEnd, userCredential.LastLogin);
  }

  [Fact]
  public void RecordSuccessfulLogin_BelowLimit_SetsPropertiesCorrectly()
  {
    UserCredential userCredential = CreateUserCredential();
    RecordFailedLogins(userCredential, UserCredential.MaxFailedAttempts - 1);
    userCredential.RecordSuccessfulLogin(_now);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Equal(_now, userCredential.LastLogin);
  }

  [Fact]
  public void RecordSuccessfulLogin_WhileLockedOut_ThrowsAndKeepsLastLogin()
  {
    UserCredential userCredential = CreateUserCredential();
    DateTimeOffset earlierLogin = _now.AddHours(-1);
    userCredential.RecordSuccessfulLogin(earlierLogin);
    RecordFailedLogins(userCredential, UserCredential.MaxFailedAttempts);

    Assert.Throws<InvalidOperationException>
    (
      () => userCredential.RecordSuccessfulLogin(_now)
    );
    Assert.Equal(earlierLogin, userCredential.LastLogin);
    Assert.Equal(_lockoutEnd, userCredential.LockoutEnd);
  }
}
