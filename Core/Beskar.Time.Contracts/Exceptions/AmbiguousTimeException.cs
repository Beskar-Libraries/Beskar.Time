using System.Globalization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Exceptions;

/// <summary>
/// Exception thrown when a local wall-clock date and time occurs twice in a time zone due to a backward transition overlap.
/// </summary>
public sealed class AmbiguousTimeException : Exception
{
   /// <summary>Gets the ambiguous local date and time.</summary>
   public LocalDateTime LocalDateTime { get; }

   /// <summary>Gets the time zone in which the local time is ambiguous.</summary>
   public DateTimeZone Zone { get; }

   /// <summary>Gets the earlier matching <see cref="ZonedDateTime"/>.</summary>
   public ZonedDateTime EarlierMapping { get; }

   /// <summary>Gets the later matching <see cref="ZonedDateTime"/>.</summary>
   public ZonedDateTime LaterMapping { get; }

   /// <summary>Initializes a new <see cref="AmbiguousTimeException"/>.</summary>
   public AmbiguousTimeException(
      LocalDateTime localDateTime,
      DateTimeZone zone,
      ZonedDateTime earlierMapping,
      ZonedDateTime laterMapping)
      : base($"Local time '{localDateTime.ToString("G", CultureInfo.InvariantCulture)}' is ambiguous in time zone '{zone.Id}' between {earlierMapping.Offset.ToString("G", CultureInfo.InvariantCulture)} and {laterMapping.Offset.ToString("G", CultureInfo.InvariantCulture)}.")
   {
      LocalDateTime = localDateTime;
      Zone = zone;
      EarlierMapping = earlierMapping;
      LaterMapping = laterMapping;
   }
}
