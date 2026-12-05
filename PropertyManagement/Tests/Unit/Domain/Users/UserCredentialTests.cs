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

  private static UserCredential CreateUserCredential() =>
    new(_userId, _passwordHash);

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
  public void Constructor_WithEmptyUserId_Throws() => Assert.ThrowsAny<ArgumentException>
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
  public void RecordFailedLogin_ReachesLimit_ResetsFailedAttempts()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);

    Assert.Equal(0, userCredential.FailedAttempts);
  }

  [Fact]
  public void RecordFailedLogin_TwoFailures_NotLocked()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);

    Assert.False(userCredential.IsLockedOut(_now));
  }

  [Fact]
  public void RecordFailedLogin_ThreeFailures_Locked()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);

    Assert.True(userCredential.IsLockedOut(_now));
  }

  [Fact]
  public void IsLockedOut_BeforeLockoutEnd_IsLockedOut()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    DateTimeOffset beforeLockout =
      (_now + UserCredential.LockoutDuration).AddMinutes(-1);

    Assert.True(userCredential.IsLockedOut(beforeLockout));
  }

  [Fact]
  public void IsLockedOut_AfterLockoutEnd_IsNotLockedOut()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    DateTimeOffset afterLockout =
      (_now + UserCredential.LockoutDuration).AddMinutes(1);

    Assert.False(userCredential.IsLockedOut(afterLockout));
  }

  [Fact]
  public void RecordFailedLogin_DuringLockout_IsIgnored()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now.AddHours(1));

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Equal
    (
      _now + UserCredential.LockoutDuration, userCredential.LockoutEnd
    );
  }

  [Fact]
  public void RecordFailedLogin_SingleFailureAfterLockoutEnd_DoesNotLockOut()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    DateTimeOffset afterLockOut =
      (_now + UserCredential.LockoutDuration).AddMinutes(1);
    userCredential.RecordFailedLogin(afterLockOut);

    Assert.False(userCredential.IsLockedOut(afterLockOut));
  }

  [Fact]
  public void ResetPasswordHash_WithValidData_SetsAllProperties()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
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

  [Fact]
  public void RecordSuccessfulLogin_AfterLockout_SetsPropertiesCorrectly()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    DateTimeOffset afterLockOut =
      (_now + UserCredential.LockoutDuration).AddMinutes(1);
    userCredential.RecordFailedLogin(afterLockOut);
    userCredential.RecordSuccessfulLogin(afterLockOut);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Equal(afterLockOut, userCredential.LastLogin);
  }

  [Fact]
  public void RecordSuccessfulLogin_AfterTwoFailedAttempts_SetsPropertiesCorrectly()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordSuccessfulLogin(_now);

    Assert.Equal(0, userCredential.FailedAttempts);
    Assert.Null(userCredential.LockoutEnd);
    Assert.Equal(_now, userCredential.LastLogin);
  }

  [Fact]
  public void RecordSuccessfulLogin_WhileLockedOut_Throws()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);
    userCredential.RecordFailedLogin(_now);

    Assert.Throws<InvalidOperationException>
    (
      () => userCredential.RecordSuccessfulLogin(_now)
    );
  }

  [Fact]
  public void RecordSuccessfulLogin_WhileLockedOut_KeepsLoginUnchanged()
  {
    UserCredential userCredential = CreateUserCredential();
    userCredential.RecordSuccessfulLogin(_now);
    DateTimeOffset afterSuccessfulLogin = _now.AddHours(1);
    userCredential.RecordFailedLogin(afterSuccessfulLogin);
    userCredential.RecordFailedLogin(afterSuccessfulLogin);
    userCredential.RecordFailedLogin(afterSuccessfulLogin);

    Assert.Throws<InvalidOperationException>
    (
      () => userCredential.RecordSuccessfulLogin(afterSuccessfulLogin)
    );
    Assert.Equal(_now, userCredential.LastLogin);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void ResetPasswordHash_BlankHash_Throws(
    string? resetPasswordHash
  )
  {
    UserCredential userCredential = CreateUserCredential();
    Assert.ThrowsAny<ArgumentException>
    (
      () => userCredential.ResetPasswordHash(resetPasswordHash!)
    );
  }
}
