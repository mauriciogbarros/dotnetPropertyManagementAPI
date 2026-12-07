namespace PropertyManagement.Backend.Domain.Users;

public sealed class Admin : User
{
  // Used by EF Core when loading from the database.
  private Admin() { }

  public Admin
  (
    string firstName,
    string lastName,
    string phoneNumber,
    string email,
    DateOnly dateOfBirth,
    DateOnly today
  ) : base(firstName, lastName, phoneNumber, email, dateOfBirth, today) { }
}
