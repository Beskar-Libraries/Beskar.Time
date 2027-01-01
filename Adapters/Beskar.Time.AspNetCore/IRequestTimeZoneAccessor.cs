using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.AspNetCore;

/// <summary>
/// Scoped per-request accessor providing the validated client <see cref="DateTimeZone"/> and bound <see cref="ZonedClock"/>.
/// </summary>
public interface IRequestTimeZoneAccessor
{
   /// <summary>Gets the resolved <see cref="DateTimeZone"/> for the active HTTP request.</summary>
   public DateTimeZone TimeZone { get; }

   /// <summary>Gets a <see cref="ZonedClock"/> anchored to the active request's <see cref="TimeZone"/>.</summary>
   public ZonedClock Clock { get; }

   /// <summary>Gets whether the active time zone came from a validated client header or query parameter rather than the default fallback.</summary>
   public bool WasResolvedFromRequest { get; }
}
