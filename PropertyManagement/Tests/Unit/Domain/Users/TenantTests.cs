using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class TenantTests
{
  private const string _validFirstName = "Ada";
  private const string _validLastName = "Lovelace";
  private const string _validPhoneNumber = "+1 555 0100";
  private const string _validEmail = "ada@example.com";
  private static readonly DateOnly _validDateOfBirth = new(1815, 12, 10);
  private static readonly DateOnly _today = new(2026, 12, 7);
  private const string _validEmergencyContactName = "Warren Buffet";
  private const string _validEmergencyContactPhoneNumber = "+1 444 0002";
  private static readonly EmergencyContact _validEmergencyContact =
    new(_validEmergencyContactName, _validEmergencyContactPhoneNumber);

  private static Tenant CreateTenant
  (
    string firstName = _validFirstName,
    string lastName = _validLastName,
    string phoneNumber = _validPhoneNumber,
    string email = _validEmail,
    DateOnly? dateOfBirth = null,
    EmergencyContact? emergencyContact = null
  ) => new
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth ?? _validDateOfBirth,
    _today,
    emergencyContact
  );

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    Tenant tenant = CreateTenant(emergencyContact: _validEmergencyContact);

    Assert.Equal(_validFirstName, tenant.FirstName);
    Assert.Equal(_validLastName, tenant.LastName);
    Assert.Equal(_validDateOfBirth, tenant.DateOfBirth);
    Assert.Equal(_validPhoneNumber, tenant.PhoneNumber);
    Assert.Equal(_validEmail, tenant.Email);
    Assert.Equal(_validEmergencyContact, tenant.EmergencyContact);
  }

  [Fact]
  public void Constructor_WithoutEmergencyContact_HasNoEmergencyContact()
  {
    Tenant tenant = CreateTenant();

    Assert.Null(tenant.EmergencyContact);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankFirstName_Throws
  (
    string? firstName
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateTenant(firstName: firstName!)
  );

  [Fact]
  public void UpdateEmergencyContact_WithValidEmergencyContact_UpdatesCorrectly()
  {
    Tenant tenant = CreateTenant(emergencyContact: _validEmergencyContact);
    EmergencyContact otherEmergencyContact =
      new("Charlie Munger", "+1 444 0003");
    tenant.UpdateEmergencyContact(otherEmergencyContact);

    Assert.Equal(otherEmergencyContact, tenant.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WithNull_Throws()
  {
    Tenant tenant = CreateTenant(emergencyContact: _validEmergencyContact);

    Assert.Throws<ArgumentNullException>
    (
      () => tenant.UpdateEmergencyContact(null!)
    );
  }

  [Fact]
  public void RemoveEmergencyContact_ClearsEmergencyContact()
  {
    Tenant tenant = CreateTenant(emergencyContact: _validEmergencyContact);
    tenant.RemoveEmergencyContact();

    Assert.Null(tenant.EmergencyContact);
  }
}
