namespace PropertyManagement.Backend.Domain.Users;

public class UserCredential
{
  public const int MaxFailedAttempts = 3;
  public static readonly TimeSpan LockoutDuration = TimeSpan.FromHours(2);

  public Guid UserId
  {
    get;
    private set
    {
      if (value == Guid.Empty)
      {
        throw new ArgumentException
        (
          "User id is required.",
          nameof(UserId)
        );
      }
      field = value;
    }
  }
  public string PasswordHash
  {
    get;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      field = value;
    }
  } = null!;
  public int FailedAttempts { get; private set; }
  public DateTimeOffset? LockoutEnd { get; private set; }
  public DateTimeOffset? LastLogin { get; private set; }

  // Used by EF Core when loading from the database
  private UserCredential() { }

  public UserCredential(Guid userId, string passwordHash)
  {
    UserId = userId;
    ResetPasswordHash(passwordHash);
  }

  public void ResetPasswordHash(string passwordHash)
  {
    PasswordHash = passwordHash;
    FailedAttempts = 0;
    LockoutEnd = null;
  }

  public void RecordFailedLogin(DateTimeOffset now)
  {
    if (!IsLockedOut(now))
    {
      FailedAttempts += 1;
      if (FailedAttempts == MaxFailedAttempts) SetLockoutEnd(now);
    }
  }

  public void RecordSuccessfulLogin(DateTimeOffset now)
  {
    if (IsLockedOut(now))
    {
      throw new InvalidOperationException
      (
        "Cannot record a successful login while the account is locked out."
      );
    }
    FailedAttempts = 0;
    LockoutEnd = null;
    LastLogin = now;
  }

  private void SetLockoutEnd(DateTimeOffset now)
  {
    FailedAttempts = 0;
    LockoutEnd = now + LockoutDuration;
  }

  public bool IsLockedOut(DateTimeOffset now) =>
    LockoutEnd > now;
}
