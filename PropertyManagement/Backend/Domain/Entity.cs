namespace PropertyManagement.Backend.Domain;

public abstract class Entity
{
  public Guid Id { get; }

  protected Entity()
  {
    Id = Guid.CreateVersion7();
  }
}
