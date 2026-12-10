using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class EmergencyContactTests
{
  private static EmergencyContact CreateEmergencyContact
  (
    string name = UserTestData.EmergencyContactName,
    string phoneNumber = UserTestData.EmergencyContactPhoneNumber
  ) => new(name, phoneNumber);

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    EmergencyContact emergencyContact = CreateEmergencyContact();

    Assert.Equal(UserTestData.EmergencyContactName, emergencyContact.Name);
    Assert.Equal
    (
      UserTestData.EmergencyContactPhoneNumber,
      emergencyContact.PhoneNumber
    );
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankName_Throws
  (
    string? name
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateEmergencyContact(name: name!)
  );

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankPhone_Throws
  (
    string? phoneNumber
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateEmergencyContact(phoneNumber: phoneNumber!)
  );

  [Fact]
  public void Equality_SameValues_AreEqual()
  {
    EmergencyContact emergencyContactA = CreateEmergencyContact();
    EmergencyContact emergencyContactB = CreateEmergencyContact();

    Assert.Equal(emergencyContactA, emergencyContactB);
  }

  [Fact]
  public void Equality_DifferentNames_AreNotEqual()
  {
    EmergencyContact emergencyContactA = CreateEmergencyContact();
    EmergencyContact emergencyContactB = CreateEmergencyContact
    (
      name: UserTestData.OtherEmergencyContact.Name
    );

    Assert.NotEqual(emergencyContactA, emergencyContactB);
  }

  [Fact]
  public void Equality_DifferentPhones_AreNotEqual()
  {
    EmergencyContact emergencyContactA = CreateEmergencyContact();
    EmergencyContact emergencyContactB = CreateEmergencyContact
    (
      phoneNumber: UserTestData.OtherEmergencyContact.PhoneNumber
    );

    Assert.NotEqual(emergencyContactA, emergencyContactB);
  }

  [Theory]
  [InlineData
  (
    " " + UserTestData.EmergencyContactName + " ",
    UserTestData.EmergencyContactPhoneNumber
  )]
  [InlineData
  (
    UserTestData.EmergencyContactName,
    " " + UserTestData.EmergencyContactPhoneNumber + " "
  )]
  public void Constructor_WithSurroundingWhitespace_TrimsValues
  (
    string name, string phoneNumber
  )
  {
    EmergencyContact emergencyContact = CreateEmergencyContact
    (
      name, phoneNumber
    );

    Assert.Equal(UserTestData.EmergencyContactName, emergencyContact.Name);
    Assert.Equal
    (
      UserTestData.EmergencyContactPhoneNumber,
      emergencyContact.PhoneNumber
    );
  }
}
