namespace PropertyManagement.Backend.Domain.Users;

public sealed record EmergencyContact
{
  public string Name { get; } = null!;
  public string PhoneNumber { get; } = null!;

  // Used by EF Core when loading from the database.
  private EmergencyContact() { }

  public EmergencyContact(string name, string phoneNumber)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);
    Name = name.Trim();
    PhoneNumber = phoneNumber.Trim();
  }
}
