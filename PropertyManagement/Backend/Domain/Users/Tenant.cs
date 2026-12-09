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
    string phoneNumber,
    string email,
    DateOnly dateOfBirth,
    DateOnly today,
    EmergencyContact? emergencyContact = null
  ) : base(firstName, lastName, phoneNumber, email, dateOfBirth, today)
  {
    EmergencyContact = emergencyContact;
  }

  public void UpdateEmergencyContact(EmergencyContact emergencyContact)
  {
    ArgumentNullException.ThrowIfNull(emergencyContact);
    CheckIsActive();
    EmergencyContact = emergencyContact;
  }

  public void RemoveEmergencyContact()
  {
    CheckIsActive();
    EmergencyContact = null;
  }
}
