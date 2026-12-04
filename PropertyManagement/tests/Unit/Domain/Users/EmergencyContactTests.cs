using PropertyManagement.Domain.Users;

namespace PropertyManagement.Domain.UnitTests.Users;

public class EmergencyContactTests
{
  private const string _validName = "Warren Buffet";
  private const string _validPhone = "+1 444 0002";

  private static EmergencyContact CreateEmergencyContact
  (
    string name = _validName,
    string phone = _validPhone
  ) => new(name, phone);

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    EmergencyContact emergencyContact = CreateEmergencyContact();

    Assert.Equal(_validName, emergencyContact.Name);
    Assert.Equal(_validPhone, emergencyContact.Phone);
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
    string? phone
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateEmergencyContact(phone: phone!)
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
      name: "Charlie Munger"
    );

    Assert.NotEqual(emergencyContactA, emergencyContactB);
  }

  [Fact]
  public void Equality_DifferentPhones_AreNotEqual()
  {
    EmergencyContact emergencyContactA = CreateEmergencyContact();
    EmergencyContact emergencyContactB = CreateEmergencyContact
    (
      phone: "+1 444 0003"
    );

    Assert.NotEqual(emergencyContactA, emergencyContactB);
  }

  [Theory]
  [InlineData(" Warren Buffet ", _validPhone)]
  [InlineData(_validName, " +1 444 0002 ")]
  public void Constructor_WithSurroundingWhitespace_TrimsValues
  (
    string name, string phone
  )
  {
    EmergencyContact emergencyContact = CreateEmergencyContact
    (
      name, phone
    );

    Assert.Equal(_validName, emergencyContact.Name);
    Assert.Equal(_validPhone, emergencyContact.Phone);
  }
}
