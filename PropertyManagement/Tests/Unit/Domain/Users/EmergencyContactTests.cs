using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain.Users;

public class EmergencyContactTests
{
  private static EmergencyContact CreateEmergencyContact
  (
    string name = TestData.EmergencyContactName,
    string phoneNumber = TestData.EmergencyContactPhoneNumber
  ) => new(name, phoneNumber);

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    EmergencyContact emergencyContact = CreateEmergencyContact();

    Assert.Equal(TestData.EmergencyContactName, emergencyContact.Name);
    Assert.Equal
    (
      TestData.EmergencyContactPhoneNumber,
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
      name: TestData.OtherEmergencyContact.Name
    );

    Assert.NotEqual(emergencyContactA, emergencyContactB);
  }

  [Fact]
  public void Equality_DifferentPhones_AreNotEqual()
  {
    EmergencyContact emergencyContactA = CreateEmergencyContact();
    EmergencyContact emergencyContactB = CreateEmergencyContact
    (
      phoneNumber: TestData.OtherEmergencyContact.PhoneNumber
    );

    Assert.NotEqual(emergencyContactA, emergencyContactB);
  }

  [Theory]
  [InlineData
  (
    " " + TestData.EmergencyContactName + " ",
    TestData.EmergencyContactPhoneNumber
  )]
  [InlineData
  (
    TestData.EmergencyContactName,
    " " + TestData.EmergencyContactPhoneNumber + " "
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

    Assert.Equal(TestData.EmergencyContactName, emergencyContact.Name);
    Assert.Equal
    (
      TestData.EmergencyContactPhoneNumber,
      emergencyContact.PhoneNumber
    );
  }
}
