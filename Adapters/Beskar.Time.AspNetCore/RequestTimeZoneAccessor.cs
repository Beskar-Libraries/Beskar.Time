using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.AspNetCore;

/// <summary>
/// Default scoped implementation of <see cref="IRequestTimeZoneAccessor"/>.
/// </summary>
public sealed class RequestTimeZoneAccessor : IRequestTimeZoneAccessor
{
   private readonly IClock _clock;
   private DateTimeZone _timeZone;
   private ZonedClock? _zonedClock;
   private bool _wasResolvedFromRequest;

   /// <summary>Initializes a new <see cref="RequestTimeZoneAccessor"/> defaulting to <paramref name="defaultZone"/>.</summary>
   public RequestTimeZoneAccessor(IClock clock, DateTimeZone defaultZone)
   {
      ArgumentNullException.ThrowIfNull(clock);
      ArgumentNullException.ThrowIfNull(defaultZone);
      _clock = clock;
      _timeZone = defaultZone;
   }

   /// <inheritdoc />
   public DateTimeZone TimeZone => _timeZone;

   /// <inheritdoc />
   public ZonedClock Clock => _zonedClock ??= new ZonedClock(_clock, _timeZone);

   /// <inheritdoc />
   public bool WasResolvedFromRequest => _wasResolvedFromRequest;

   internal void SetZone(DateTimeZone zone, bool fromRequest)
   {
      ArgumentNullException.ThrowIfNull(zone);

      if (!ReferenceEquals(_timeZone, zone))
      {
         _timeZone = zone;
         _zonedClock = null;
      }

      _wasResolvedFromRequest = fromRequest;
   }
}
