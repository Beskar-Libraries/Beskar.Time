using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Extensions;

/// <summary>
/// Ergonomic string-ID time zone projection extensions powered by <see cref="DateTimeZoneProviders.Default"/> or a supplied <see cref="ITimeZoneProvider"/>.
/// </summary>
public static class TimeZoneLookupExtensions
{
   extension(Instant instant)
   {
      /// <summary>Projects this instant into the time zone identified by <paramref name="timeZoneId"/>.</summary>
      public ZonedDateTime InZone(string timeZoneId, ITimeZoneProvider? provider = null)
      {
         ArgumentNullException.ThrowIfNull(timeZoneId);
         var zone = (provider ?? DateTimeZoneProviders.Default).GetZone(timeZoneId);
         return instant.InZone(zone);
      }
   }

   extension(LocalDateTime localDateTime)
   {
      /// <summary>Resolves this local date-time strictly in <paramref name="timeZoneId"/>.</summary>
      public ZonedDateTime InZoneStrictly(string timeZoneId, ITimeZoneProvider? provider = null)
      {
         ArgumentNullException.ThrowIfNull(timeZoneId);
         var zone = (provider ?? DateTimeZoneProviders.Default).GetZone(timeZoneId);
         return localDateTime.InZoneStrictly(zone);
      }

      /// <summary>Resolves this local date-time leniently in <paramref name="timeZoneId"/>.</summary>
      public ZonedDateTime InZoneLeniently(string timeZoneId, ITimeZoneProvider? provider = null)
      {
         ArgumentNullException.ThrowIfNull(timeZoneId);
         var zone = (provider ?? DateTimeZoneProviders.Default).GetZone(timeZoneId);
         return localDateTime.InZoneLeniently(zone);
      }

      /// <summary>Resolves this local date-time in <paramref name="timeZoneId"/> using <paramref name="resolveMode"/>.</summary>
      public ZonedDateTime InZone(string timeZoneId, TransitionResolveMode resolveMode, ITimeZoneProvider? provider = null)
      {
         ArgumentNullException.ThrowIfNull(timeZoneId);
         var zone = (provider ?? DateTimeZoneProviders.Default).GetZone(timeZoneId);
         return localDateTime.InZone(zone, resolveMode);
      }
   }

   extension(ZonedDateTime zonedDateTime)
   {
      /// <summary>Converts this zoned date-time to the same physical instant in <paramref name="targetTimeZoneId"/>.</summary>
      public ZonedDateTime WithZone(string targetTimeZoneId, ITimeZoneProvider? provider = null)
      {
         ArgumentNullException.ThrowIfNull(targetTimeZoneId);
         var zone = (provider ?? DateTimeZoneProviders.Default).GetZone(targetTimeZoneId);
         return zonedDateTime.WithZone(zone);
      }
   }
}
