using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Clocks;

/// <summary>
/// Clock bound to a specific <see cref="DateTimeZone"/> for ergonomic local and zoned current-time queries.
/// </summary>
public sealed class ZonedClock : IClock
{
   /// <summary>Gets the underlying UTC clock.</summary>
   public IClock Clock { get; }

   /// <summary>Gets the time zone applied to instants read from <see cref="Clock"/>.</summary>
   public DateTimeZone Zone { get; }

   /// <summary>Initializes a new <see cref="ZonedClock"/>.</summary>
   public ZonedClock(IClock clock, DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(clock);
      ArgumentNullException.ThrowIfNull(zone);
      Clock = clock;
      Zone = zone;
   }

   /// <inheritdoc />
   public Instant GetCurrentInstant() => Clock.GetCurrentInstant();

   /// <summary>Returns the current <see cref="ZonedDateTime"/> in <see cref="Zone"/>.</summary>
   public ZonedDateTime GetCurrentZonedDateTime() => Clock.GetCurrentInstant().InZone(Zone);

   /// <summary>Returns the current <see cref="OffsetDateTime"/> in <see cref="Zone"/>.</summary>
   public OffsetDateTime GetCurrentOffsetDateTime() => GetCurrentZonedDateTime().OffsetDateTime;

   /// <summary>Returns the current wall-clock <see cref="LocalDateTime"/> in <see cref="Zone"/>.</summary>
   public LocalDateTime GetCurrentLocalDateTime() => GetCurrentZonedDateTime().LocalDateTime;

   /// <summary>Returns the current calendar <see cref="LocalDate"/> in <see cref="Zone"/>.</summary>
   public LocalDate GetCurrentDate() => GetCurrentZonedDateTime().Date;

   /// <summary>Returns the current wall-clock <see cref="LocalTime"/> in <see cref="Zone"/>.</summary>
   public LocalTime GetCurrentTimeOfDay() => GetCurrentZonedDateTime().TimeOfDay;

   /// <summary>Returns a new <see cref="ZonedClock"/> viewing the same underlying <see cref="Clock"/> in <paramref name="targetZone"/>.</summary>
   public ZonedClock InZone(DateTimeZone targetZone) => new(Clock, targetZone);
}
