using System.Text.RegularExpressions;

namespace PropertyManagement.Backend.Domain.Users;

public abstract partial class User : Entity
{
  private string _firstName = string.Empty;
  private string _lastName = string.Empty;
  private DateOnly _dateOfBirth;
  private string _phoneNumber = string.Empty;
  private string _email = string.Empty;

  public string FirstName
  {
    get => _firstName;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      _firstName = value;
    }
  }

  public string LastName
  {
    get => _lastName;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      _lastName = value;
    }
  }

  public DateOnly DateOfBirth
  {
    get => _dateOfBirth;
    private set
    {
      if (value >= DateOnly.FromDateTime(DateTime.UtcNow))
      {
        throw new ArgumentException
        (
          "Date of birth must be in the past.",
          nameof(DateOfBirth)
        );
      }
      _dateOfBirth = value;
    }
  }

  public string PhoneNumber
  {
    get => _phoneNumber;
    private set
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(value);
      _phoneNumber = value;
    }
  }

  public bool IsActive { get; private set; } = true;

  public string Email
  {
    get => _email;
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
      _email = email;
    }
  }

  public DateTimeOffset CreatedAt { get; private set; }

  public DateTimeOffset UpdatedAt { get; private set; }

  // Used by EF Core when loading from the database
  protected User() { }

  protected User
  (
    string firstName,
    string lastName,
    DateOnly dateOfBirth,
    string phoneNumber,
    string email
  )
  {
    UpdatePersonalInfo
    (
      firstName,
      lastName,
      dateOfBirth,
      phoneNumber
    );
    UpdateEmail(email);
  }

  public void UpdatePersonalInfo
  (
    string firstName,
    string lastName,
    DateOnly dateOfBirth,
    string phoneNumber
  )
  {
    FirstName = firstName;
    LastName = lastName;
    DateOfBirth = dateOfBirth;
    PhoneNumber = phoneNumber;
  }

  public void UpdateEmail(string email) => Email = email;

  public void Activate() => IsActive = true;

  public void Deactivate() => IsActive = false;

  [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
  private static partial Regex EmailPattern();
}
