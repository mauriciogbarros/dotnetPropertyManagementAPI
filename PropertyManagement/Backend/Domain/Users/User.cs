using System.Text.RegularExpressions;

namespace PropertyManagement.Backend.Domain.Users;

public abstract partial class User : Entity
{
  public string FirstName { get; private set; } = string.Empty;

  public string LastName { get; private set; } = string.Empty;

  public string PhoneNumber { get; private set; } = string.Empty;

  public string Email { get; private set; } = string.Empty;

  public DateOnly DateOfBirth { get; private set; }

  public DateTimeOffset CreatedAt { get; private set; }

  public DateTimeOffset UpdatedAt { get; private set; }

  public bool IsActive { get; private set; }

  // Used by EF Core when loading from the database.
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
    string checkedFirstName = Required(firstName, nameof(firstName));
    string checkedLastName = Required(lastName, nameof(lastName));
    string checkedPhoneNumber = Required(phoneNumber, nameof(phoneNumber));
    string checkedEmail = ValidEmail(email);

    FirstName = checkedFirstName;
    LastName = checkedLastName;
    PhoneNumber = checkedPhoneNumber;
    Email = checkedEmail;
    DateOfBirth = dateOfBirth;
    IsActive = true;
  }

  // Every value is checked before anything is assigned, so a failed update
  // leaves the user unchanged.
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
    if (dateOfBirth is not null) CheckDateOfBirth(dateOfBirth.Value, today);
    string? checkedFirstName =
      firstName is null ? null : Required(firstName, nameof(firstName));
    string? checkedLastName =
      lastName is null ? null : Required(lastName, nameof(lastName));
    string? checkedPhoneNumber =
      phoneNumber is null ? null : Required(phoneNumber, nameof(phoneNumber));
    string? checkedEmail = email is null ? null : ValidEmail(email);

    FirstName = checkedFirstName ?? FirstName;
    LastName = checkedLastName ?? LastName;
    PhoneNumber = checkedPhoneNumber ?? PhoneNumber;
    Email = checkedEmail ?? Email;
    DateOfBirth = dateOfBirth ?? DateOfBirth;
  }

  protected void Activate() => IsActive = true;

  protected void Deactivate() => IsActive = false;

  protected void CheckIsActive()
  {
    if (!IsActive) throw new InvalidOperationException
    (
      "Invalid operation: Cannot update an inactive user."
    );
  }

  private static void CheckDateOfBirth(DateOnly dateOfBirth, DateOnly today)
  {
    if (dateOfBirth > today.AddYears(-18)) throw new ArgumentException
    (
      "User must be at least 18 years old.",
      nameof(dateOfBirth)
    );
  }

  private static string Required(string value, string paramName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
    return value.Trim();
  }

  private static string ValidEmail(string email)
  {
    string checkedEmail = Required(email, nameof(email));
    if (!EmailPattern().IsMatch(checkedEmail)) throw new ArgumentException
    (
      "Invalid email format.",
      nameof(email)
    );
    return checkedEmail;
  }

  [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
  private static partial Regex EmailPattern();
}
