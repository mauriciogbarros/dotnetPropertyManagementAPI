namespace PropertyManagement.Domain.Users;

public sealed record EmergencyContact
{
  public string Name { get; } = null!;
  public string Phone { get; } = null!;

  // Used by EF Core when loading from the database.
  private EmergencyContact() { }

  public EmergencyContact(string name, string phone)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentException.ThrowIfNullOrWhiteSpace(phone);
    Name = name.Trim();
    Phone = phone.Trim();
  }
}
