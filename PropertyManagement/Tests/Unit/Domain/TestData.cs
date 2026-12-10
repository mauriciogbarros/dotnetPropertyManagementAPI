using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain;

// Valid default values shared by the domain test classes. Values used by a
// single test class stay in that class.
internal static class TestData
{
  public const string FirstName = "Ada";
  public const string LastName = "Lovelace";
  public const string PhoneNumber = "+1 555 0100";
  public const string Email = "ada@example.com";
  public static readonly DateOnly DateOfBirth = new(1990, 5, 17);

  // A fixed "today", so no test depends on the clock.
  public static readonly DateOnly Today = new(2026, 12, 7);

  public const string EmergencyContactName = "Warren Buffet";
  public const string EmergencyContactPhoneNumber = "+1 444 0002";
  public static readonly EmergencyContact EmergencyContact =
    new(EmergencyContactName, EmergencyContactPhoneNumber);
  public static readonly EmergencyContact OtherEmergencyContact =
    new("Charlie Munger", "+1 444 0003");

  public static readonly Guid HiredBy = Guid.CreateVersion7();
  public static readonly Guid ActorId = Guid.CreateVersion7();
  public static readonly Guid OtherActorId = Guid.CreateVersion7();
  public static readonly DateOnly TerminationDate = Today.AddDays(14);
  public static readonly DateOnly RehireDate = Today.AddDays(30);
}
