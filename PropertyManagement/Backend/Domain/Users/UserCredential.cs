namespace PropertyManagement.Backend.Domain.Users;

public sealed class UserCredential
{
  public const int MaxFailedAttempts = 3;
  public static readonly TimeSpan LockoutDuration = TimeSpan.FromHours(2);

  public Guid UserId { get; private set; }
  public string PasswordHash { get; private set; } = null!;
  public int FailedAttempts { get; private set; }
  public DateTimeOffset? LockoutEnd { get; private set; }
  public DateTimeOffset? LastLogin { get; private set; }

  // Used by EF Core when loading from the database.
  private UserCredential() { }

  public UserCredential(Guid userId, string passwordHash)
  {
    Guard.ThrowIfEmpty(userId);
    ResetPasswordHash(passwordHash);
    UserId = userId;
  }

  public void ResetPasswordHash(string passwordHash)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
    PasswordHash = passwordHash;
    ClearLockout();
  }

  public void RecordFailedLogin(DateTimeOffset now)
  {
    if (IsLockedOut(now)) return;
    FailedAttempts += 1;
    if (FailedAttempts == MaxFailedAttempts) LockOut(now);
  }

  public void RecordSuccessfulLogin(DateTimeOffset now)
  {
    if (IsLockedOut(now)) throw new InvalidOperationException
    (
      "Cannot record a successful login while the account is locked out."
    );
    ClearLockout();
    LastLogin = now;
  }

  public bool IsLockedOut(DateTimeOffset now) => LockoutEnd > now;

  // Starts a lockout; failures during it are ignored, so the count restarts.
  private void LockOut(DateTimeOffset now)
  {
    FailedAttempts = 0;
    LockoutEnd = now + LockoutDuration;
  }

  private void ClearLockout()
  {
    FailedAttempts = 0;
    LockoutEnd = null;
  }
}
