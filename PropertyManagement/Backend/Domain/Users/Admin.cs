namespace PropertyManagement.Backend.Domain.Users;

public sealed class Admin : User
{
  // Used by EF Core when loading from the database.
  private Admin() { }

  public Admin
  (
    string firstName,
    string lastName,
    DateOnly dateOfBirth,
    string phoneNumber,
    string email
  ) : base(firstName, lastName, dateOfBirth, phoneNumber, email) { }
}
