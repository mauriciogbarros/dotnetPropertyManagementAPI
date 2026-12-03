namespace PropertyManagement.Domain.Users;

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
  } = string.Empty;
  public int FailedAttempts { get; private set; }
  public DateTimeOffset? LockoutEnd { get; private set; }
  public DateTimeOffset? LastLogin { get; private set; }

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
