namespace PropertyManagement.Backend.Domain.Users;

public sealed class Tenant : User
{
  public EmergencyContact? EmergencyContact { get; private set; }

  // Used by EF Core when loading from the database.
  private Tenant() { }

  public Tenant
  (
    string firstName,
    string lastName,
    DateOnly dateOfBirth,
    string phoneNumber,
    string email,
    EmergencyContact? emergencyContact = null
  ) : base(firstName, lastName, dateOfBirth, phoneNumber, email)
  {
    EmergencyContact = emergencyContact;
  }

  public void UpdateEmergencyContact(EmergencyContact emergencyContact)
  {
    ArgumentNullException.ThrowIfNull(emergencyContact);
    EmergencyContact = emergencyContact;
  }

  public void RemoveEmergencyContact() => EmergencyContact = null;
}
