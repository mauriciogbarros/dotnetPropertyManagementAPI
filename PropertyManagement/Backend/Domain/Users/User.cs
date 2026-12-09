using System.Text.RegularExpressions;

namespace PropertyManagement.Backend.Domain.Users;

public abstract partial class User : Entity
{
  public string FirstName
  {
    get;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      field = value;
    }
  } = string.Empty;

  public string LastName
  {
    get;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      field = value;
    }
  } = string.Empty;

  public string PhoneNumber
  {
    get;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      field = value;
    }
  } = string.Empty;

  public string Email
  {
    get;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      string email = value.Trim();
      if (!EmailPattern().IsMatch(email))
      {
        throw new ArgumentException
        (
          "Invalid email format.",
          nameof(Email)
        );
      }
      field = email;
    }
  } = string.Empty;

  public DateOnly DateOfBirth { get; private set; }

  public DateTimeOffset CreatedAt { get; private set; }

  public DateTimeOffset UpdatedAt { get; private set; }

  public bool IsActive { get; private set; }

  // Used by EF Core when loading from the database
  protected User() { }

  protected User
  (
    string firstName,
    string lastName,
    string phoneNumber,
    string email,
    DateOnly dateOfBirth,
    DateOnly today
  )
  {
    CheckDateOfBirth(dateOfBirth, today);
    DateOfBirth = dateOfBirth;
    FirstName = firstName;
    LastName = lastName;
    PhoneNumber = phoneNumber;
    Email = email;
    IsActive = true;
  }

  public void UpdatePersonalInfo
  (
    DateOnly today,
    string? firstName = null,
    string? lastName = null,
    string? phoneNumber = null,
    string? email = null,
    DateOnly? dateOfBirth = null
  )
  {
    CheckIsActive();
    if (dateOfBirth is not null)
    {
      CheckDateOfBirth(dateOfBirth.Value, today);
      DateOfBirth = dateOfBirth.Value;
    }
    if (firstName is not null) FirstName = firstName;
    if (lastName is not null) LastName = lastName;
    if (phoneNumber is not null) PhoneNumber = phoneNumber;
    if (email is not null) Email = email;
  }

  protected void Activate() => IsActive = true;

  protected void Deactivate() => IsActive = false;

  private static void CheckDateOfBirth(DateOnly dateOfBirth, DateOnly today)
  {
    if (dateOfBirth > today.AddYears(-18)) throw new ArgumentException
    (
      "User must be at least 18 years old.",
      nameof(dateOfBirth)
    );
  }

  [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
  private static partial Regex EmailPattern();

  protected void CheckIsActive()
  {
    if (!IsActive) throw new InvalidOperationException
    (
      "Invalid operation: Cannot update of an inactive user."
    );
  }
}
