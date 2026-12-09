using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class TenantTests
{
  private static Tenant CreateTenant
  (
    string firstName = TestData.FirstName,
    string lastName = TestData.LastName,
    string phoneNumber = TestData.PhoneNumber,
    string email = TestData.Email,
    DateOnly? dateOfBirth = null,
    EmergencyContact? emergencyContact = null
  ) => new
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth ?? TestData.DateOfBirth,
    TestData.Today,
    emergencyContact
  );

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    Tenant tenant = CreateTenant(emergencyContact: TestData.EmergencyContact);

    Assert.Equal(TestData.FirstName, tenant.FirstName);
    Assert.Equal(TestData.LastName, tenant.LastName);
    Assert.Equal(TestData.DateOfBirth, tenant.DateOfBirth);
    Assert.Equal(TestData.PhoneNumber, tenant.PhoneNumber);
    Assert.Equal(TestData.Email, tenant.Email);
    Assert.Equal(TestData.EmergencyContact, tenant.EmergencyContact);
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
    Tenant tenant = CreateTenant(emergencyContact: TestData.EmergencyContact);
    tenant.UpdateEmergencyContact(TestData.OtherEmergencyContact);

    Assert.Equal(TestData.OtherEmergencyContact, tenant.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WithNull_Throws()
  {
    Tenant tenant = CreateTenant(emergencyContact: TestData.EmergencyContact);

    Assert.Throws<ArgumentNullException>
    (
      () => tenant.UpdateEmergencyContact(null!)
    );
  }

  [Fact]
  public void RemoveEmergencyContact_ClearsEmergencyContact()
  {
    Tenant tenant = CreateTenant(emergencyContact: TestData.EmergencyContact);
    tenant.RemoveEmergencyContact();

    Assert.Null(tenant.EmergencyContact);
  }
}
