using System.Runtime.CompilerServices;

namespace PropertyManagement.Backend.Domain;

// Argument checks shared by domain types, in the style of
// ArgumentException.ThrowIfNullOrWhiteSpace.
internal static class Guard
{
  public static void ThrowIfEmpty
  (
    Guid value,
    [CallerArgumentExpression(nameof(value))] string? paramName = null
  )
  {
    if (value == Guid.Empty) throw new ArgumentException
    (
      "An id is required; an empty Guid is not valid.",
      paramName
    );
  }
}
