using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class WageTests
{
  private static Wage CreateWage
  (
    decimal hourlyWage = UserTestData.HourlyWage,
    Guid? setBy = null,
    Guid? noteId = null
  ) => new
  (
    hourlyWage,
    UserTestData.EffectiveFrom,
    null,
    setBy ?? UserTestData.SetBy,
    noteId
  );

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    Wage wage = CreateWage();

    Assert.Equal(UserTestData.HourlyWage, wage.HourlyWage);
    Assert.Equal(UserTestData.EffectiveFrom, wage.EffectiveFrom);
    Assert.Null(wage.EffectiveTo);
    Assert.Equal(UserTestData.SetBy, wage.SetBy);
    Assert.Null(wage.NoteId);
  }

  [Fact]
  public void Constructor_WithZeroHourlyWage_Throws()
  {
    Assert.Throws<ArgumentOutOfRangeException>
    (
      () => CreateWage(0)
    );
  }

  [Fact]
  public void Constructor_WithOneCent_IsAccepted()
  {
    Wage wage = CreateWage(0.01M);

    Assert.Equal(0.01M, wage.HourlyWage);
  }

  [Fact]
  public void Constructor_WithThreeDecimals_Throws()
  {
    Assert.Throws<ArgumentException>
    (
      () => CreateWage(10.005M)
    );
  }

  [Fact]
  public void Constructor_WithEmptySetBy_Throws()
  {
    Assert.Throws<ArgumentException>
    (
      () => CreateWage(setBy: Guid.Empty)
    );
  }

  [Fact]
  public void Constructor_WithNoteId_SetsNoteId()
  {
    Wage wage = CreateWage(noteId: UserTestData.NoteId);

    Assert.Equal(UserTestData.NoteId, wage.NoteId);
  }

  [Fact]
  public void Constructor_WithEmptyNoteId_Throws()
  {
    Assert.Throws<ArgumentException>
    (
      () => CreateWage(noteId: Guid.Empty)
    );
  }

  [Fact]
  public void ClosedOn_WithDateBeforeEffectiveFrom_Throws()
  {
    Wage wage = CreateWage();

    Assert.Throws<ArgumentException>
    (
      () => wage.ClosedOn(UserTestData.EffectiveFrom.AddDays(-1))
    );
    Assert.Null(wage.EffectiveTo);
  }

  [Fact]
  public void ClosedOn_OnEffectiveFrom_IsAccepted()
  {
    Wage wage = CreateWage();
    Wage wageCopy = wage.ClosedOn(wage.EffectiveFrom);

    Assert.Equal(UserTestData.EffectiveFrom, wageCopy.EffectiveTo);
  }

  [Fact]
  public void ClosedOn_WithLaterDate_ReturnsClosedCopy()
  {
    Wage wage = CreateWage(noteId: UserTestData.NoteId);

    Wage wageCopy = wage.ClosedOn(UserTestData.EffectiveFrom.AddDays(30));
    Assert.Equal(wage.HourlyWage, wageCopy.HourlyWage);
    Assert.Equal(wage.EffectiveFrom, wageCopy.EffectiveFrom);
    Assert.Equal(UserTestData.EffectiveFrom.AddDays(30), wageCopy.EffectiveTo);
    Assert.Equal(wage.SetBy, wageCopy.SetBy);
    Assert.Null(wage.EffectiveTo);
    Assert.Equal(wage.NoteId, wageCopy.NoteId);
  }

  [Fact]
  public void ClosedOn_WhenAlreadyClosed_Throws()
  {
    Wage wage = CreateWage();
    Wage wageCopy = wage.ClosedOn(UserTestData.EffectiveFrom.AddDays(30));

    Assert.Throws<InvalidOperationException>
    (
      () => wageCopy.ClosedOn(UserTestData.EffectiveFrom.AddDays(35))
    );
    Assert.Equal(UserTestData.EffectiveFrom.AddDays(30), wageCopy.EffectiveTo);
  }
}
