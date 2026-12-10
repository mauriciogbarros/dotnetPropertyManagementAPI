using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class TenantTests
{
  private static Tenant CreateTenant
  (
    string firstName = UserTestData.FirstName,
    string lastName = UserTestData.LastName,
    string phoneNumber = UserTestData.PhoneNumber,
    string email = UserTestData.Email,
    DateOnly? dateOfBirth = null,
    EmergencyContact? emergencyContact = null
  ) => new
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth ?? UserTestData.DateOfBirth,
    UserTestData.Today,
    emergencyContact
  );

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    Tenant tenant = CreateTenant(emergencyContact: UserTestData.EmergencyContact);

    Assert.Equal(UserTestData.FirstName, tenant.FirstName);
    Assert.Equal(UserTestData.LastName, tenant.LastName);
    Assert.Equal(UserTestData.DateOfBirth, tenant.DateOfBirth);
    Assert.Equal(UserTestData.PhoneNumber, tenant.PhoneNumber);
    Assert.Equal(UserTestData.Email, tenant.Email);
    Assert.Equal(UserTestData.EmergencyContact, tenant.EmergencyContact);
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
    Tenant tenant = CreateTenant(emergencyContact: UserTestData.EmergencyContact);
    tenant.UpdateEmergencyContact(UserTestData.OtherEmergencyContact);

    Assert.Equal(UserTestData.OtherEmergencyContact, tenant.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WithNull_Throws()
  {
    Tenant tenant = CreateTenant(emergencyContact: UserTestData.EmergencyContact);

    Assert.Throws<ArgumentNullException>
    (
      () => tenant.UpdateEmergencyContact(null!)
    );
  }

  [Fact]
  public void RemoveEmergencyContact_ClearsEmergencyContact()
  {
    Tenant tenant = CreateTenant(emergencyContact: UserTestData.EmergencyContact);
    tenant.RemoveEmergencyContact();

    Assert.Null(tenant.EmergencyContact);
  }
}
