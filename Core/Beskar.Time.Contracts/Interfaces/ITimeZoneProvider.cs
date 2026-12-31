using Beskar.Memory.Results;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Interfaces;

/// <summary>
/// Provider resolving canonical IANA, Windows, or fixed-offset time zone identifiers into <see cref="DateTimeZone"/> instances.
/// </summary>
public interface ITimeZoneProvider
{
   /// <summary>Gets the underlying time zone database or runtime version identifier.</summary>
   public string VersionId { get; }

   /// <summary>Gets the known time zone identifiers advertised by this provider.</summary>
   public IReadOnlyList<string> Ids { get; }

   /// <summary>Returns the local system default <see cref="DateTimeZone"/>.</summary>
   public DateTimeZone GetSystemDefault();

   /// <summary>Returns the matching <see cref="DateTimeZone"/> or <see langword="null"/> if not found.</summary>
   public DateTimeZone? GetZoneOrNull(string id);

   /// <summary>Returns the matching <see cref="DateTimeZone"/> or throws <see cref="BeskarTimeZoneNotFoundException"/>.</summary>
   public DateTimeZone GetZone(string id);

   /// <summary>Attempts to resolve <paramref name="id"/> without throwing.</summary>
   public Result<DateTimeZone, TimeError> TryGetZone(ReadOnlySpan<char> id);

   /// <summary>Returns <see langword="true"/> when <paramref name="id"/> resolves to a valid time zone.</summary>
   public bool Contains(ReadOnlySpan<char> id);
}
