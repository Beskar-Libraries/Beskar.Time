using Beskar.Memory.Results;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class SingleZoneTestProvider : ITimeZoneProvider
{
   private readonly DateTimeZone _zone;

   public SingleZoneTestProvider(DateTimeZone zone)
   {
      _zone = zone;
   }

   public string VersionId => "test-single-zone-1";

   public IReadOnlyList<string> Ids => [_zone.Id];

   public DateTimeZone GetSystemDefault() => _zone;

   public DateTimeZone? GetZoneOrNull(string id)
      => string.Equals(id, _zone.Id, StringComparison.Ordinal) ? _zone : null;

   public DateTimeZone GetZone(string id)
      => GetZoneOrNull(id) ?? throw new BeskarTimeZoneNotFoundException(id);

   public Result<DateTimeZone, TimeError> TryGetZone(ReadOnlySpan<char> id)
      => id.SequenceEqual(_zone.Id.AsSpan())
         ? _zone
         : new TimeError(TimeErrorCode.InvalidTimeZone, "Unknown zone.");

   public bool Contains(ReadOnlySpan<char> id) => id.SequenceEqual(_zone.Id.AsSpan());
}
