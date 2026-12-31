using System.Globalization;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Calendar date and time anchored to a specific <see cref="DateTimeZone"/> and exact <see cref="UtcOffset"/>.
/// Supports RFC 9557 (IXDTF) formatting such as <c>2026-12-31T18:41:34+01:00[Europe/Berlin]</c>.
/// </summary>
public readonly record struct ZonedDateTime :
   ISpanFormattable,
   IUtf8SpanFormattable
{
   private readonly OffsetDateTime _offsetDateTime;
   private readonly DateTimeZone? _zone;

   /// <summary>Comparer that orders and equates <see cref="ZonedDateTime"/> values by their underlying UTC <see cref="Instant"/>.</summary>
   public static ZonedDateTimeInstantComparer InstantComparer { get; } = new();

   /// <summary>Initializes a <see cref="ZonedDateTime"/> by projecting <paramref name="instant"/> into <paramref name="zone"/>.</summary>
   public ZonedDateTime(Instant instant, DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(zone);
      var offset = zone.GetUtcOffset(instant);
      _offsetDateTime = instant.WithOffset(offset);
      _zone = zone;
   }

   internal ZonedDateTime(OffsetDateTime offsetDateTime, DateTimeZone zone)
   {
      _offsetDateTime = offsetDateTime;
      _zone = zone;
   }

   /// <summary>Gets the underlying <see cref="OffsetDateTime"/>.</summary>
   public OffsetDateTime OffsetDateTime => _offsetDateTime;

   /// <summary>Gets the associated <see cref="DateTimeZone"/> (defaults to <see cref="DateTimeZone.Utc"/> for <see langword="default"/>).</summary>
   public DateTimeZone Zone => _zone ?? DateTimeZone.Utc;

   /// <summary>Gets the local wall-clock date and time.</summary>
   public LocalDateTime LocalDateTime => _offsetDateTime.LocalDateTime;

   /// <summary>Gets the local calendar date.</summary>
   public LocalDate Date => _offsetDateTime.Date;

   /// <summary>Gets the local clock time of day.</summary>
   public LocalTime TimeOfDay => _offsetDateTime.TimeOfDay;

   /// <summary>Gets the active UTC offset at this instant in <see cref="Zone"/>.</summary>
   public UtcOffset Offset => _offsetDateTime.Offset;

   /// <summary>Gets the local calendar year.</summary>
   public int Year => _offsetDateTime.Year;

   /// <summary>Gets the local calendar month (1..12).</summary>
   public int Month => _offsetDateTime.Month;

   /// <summary>Gets the local day of month (1..31).</summary>
   public int Day => _offsetDateTime.Day;

   /// <summary>Gets the local ISO-8601 day of week.</summary>
   public IsoDayOfWeek DayOfWeek => _offsetDateTime.DayOfWeek;

   /// <summary>Gets the local hour (0..23).</summary>
   public int Hour => _offsetDateTime.Hour;

   /// <summary>Gets the local minute (0..59).</summary>
   public int Minute => _offsetDateTime.Minute;

   /// <summary>Gets the local second (0..59).</summary>
   public int Second => _offsetDateTime.Second;

   /// <summary>Gets the sub-second nanoseconds component (0..999,999,999).</summary>
   public int NanosecondOfSecond => _offsetDateTime.NanosecondOfSecond;

   /// <summary>Converts this zoned date-time to its exact UTC <see cref="Instant"/>.</summary>
   public Instant ToInstant() => _offsetDateTime.ToInstant();

   /// <summary>Converts this zoned date-time to a BCL <see cref="DateTimeOffset"/>.</summary>
   public DateTimeOffset ToDateTimeOffset() => _offsetDateTime.ToDateTimeOffset();

   /// <summary>Converts this zoned date-time to a UTC <see cref="DateTime"/>.</summary>
   public DateTime ToDateTimeUtc() => ToInstant().ToDateTimeUtc();

   /// <summary>Returns the <see cref="ZoneInterval"/> governing this instant in <see cref="Zone"/>.</summary>
   public ZoneInterval GetZoneInterval() => Zone.GetZoneInterval(ToInstant());

   /// <summary>Returns <see langword="true"/> when daylight saving time is active at this instant in <see cref="Zone"/>.</summary>
   public bool IsDaylightSavingTime() => GetZoneInterval().IsDaylightSavingTime;

   /// <summary>Expresses the exact same physical <see cref="Instant"/> in <paramref name="targetZone"/>.</summary>
   public ZonedDateTime WithZone(DateTimeZone targetZone)
   {
      ArgumentNullException.ThrowIfNull(targetZone);
      return new ZonedDateTime(ToInstant(), targetZone);
   }

   /// <summary>Advances along the physical UTC timeline by <paramref name="duration"/> and re-projects into <see cref="Zone"/>.</summary>
   public ZonedDateTime Plus(Duration duration) => new(ToInstant().Plus(duration), Zone);

   /// <summary>Moves backward along the physical UTC timeline by <paramref name="duration"/> and re-projects into <see cref="Zone"/>.</summary>
   public ZonedDateTime Minus(Duration duration) => new(ToInstant().Minus(duration), Zone);

   /// <summary>Advances by exact physical hours.</summary>
   public ZonedDateTime PlusHours(long hours) => Plus(Duration.FromHours(hours));

   /// <summary>Advances by exact physical minutes.</summary>
   public ZonedDateTime PlusMinutes(long minutes) => Plus(Duration.FromMinutes(minutes));

   /// <summary>Advances by exact physical seconds.</summary>
   public ZonedDateTime PlusSeconds(long seconds) => Plus(Duration.FromSeconds(seconds));

   /// <summary>
   /// Applies a calendar <see cref="Period"/> to the local wall-clock date/time, resolving DST transitions via <paramref name="resolveMode"/>
   /// (date units applied in wall-clock time first, then time units along the physical timeline).
   /// </summary>
   public ZonedDateTime Plus(Period period, TransitionResolveMode resolveMode = TransitionResolveMode.Lenient)
   {
      var current = this;

      if (period.HasDateUnits)
      {
         var dateOnlyPeriod = new Period(period.Years, period.Months, period.Weeks, period.Days);
         var nextLocal = current.LocalDateTime.Plus(dateOnlyPeriod);
         current = Zone.ResolveLocal(nextLocal, resolveMode);
      }

      if (period.HasTimeUnits)
      {
         current = current.Plus(period.ToTimeDuration());
      }

      return current;
   }

   /// <summary>Adds calendar days preserving wall-clock time of day across DST transitions using <paramref name="resolveMode"/>.</summary>
   public ZonedDateTime PlusDays(int days, TransitionResolveMode resolveMode = TransitionResolveMode.Lenient)
      => Zone.ResolveLocal(LocalDateTime.PlusDays(days), resolveMode);

   /// <summary>Adds calendar months preserving wall-clock time of day across DST transitions using <paramref name="resolveMode"/>.</summary>
   public ZonedDateTime PlusMonths(int months, TransitionResolveMode resolveMode = TransitionResolveMode.Lenient)
      => Zone.ResolveLocal(LocalDateTime.PlusMonths(months), resolveMode);

   /// <summary>Adds calendar years preserving wall-clock time of day across DST transitions using <paramref name="resolveMode"/>.</summary>
   public ZonedDateTime PlusYears(int years, TransitionResolveMode resolveMode = TransitionResolveMode.Lenient)
      => Zone.ResolveLocal(LocalDateTime.PlusYears(years), resolveMode);

   /// <summary>Adds a physical <see cref="Duration"/> to a <see cref="ZonedDateTime"/>.</summary>
   public static ZonedDateTime operator +(ZonedDateTime value, Duration duration) => value.Plus(duration);

   /// <summary>Subtracts a physical <see cref="Duration"/> from a <see cref="ZonedDateTime"/>.</summary>
   public static ZonedDateTime operator -(ZonedDateTime value, Duration duration) => value.Minus(duration);

   /// <summary>Computes the physical elapsed <see cref="Duration"/> between two <see cref="ZonedDateTime"/> values.</summary>
   public static Duration operator -(ZonedDateTime left, ZonedDateTime right) => left.ToInstant() - right.ToInstant();

   /// <inheritdoc />
   public bool Equals(ZonedDateTime other)
      => _offsetDateTime.Equals(other._offsetDateTime) && Zone.Equals(other.Zone);

   /// <inheritdoc />
   public override int GetHashCode()
      => HashCode.Combine(_offsetDateTime, Zone);

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[192];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("ZonedDateTime formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;

      if (!_offsetDateTime.TryFormat(destination, out var odtWritten, format, provider))
      {
         return false;
      }

      var pos = odtWritten;

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '[')
          || !TimeSpanFormatHelpers.TryWriteChars(destination, ref pos, Zone.Id.AsSpan())
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ']'))
      {
         return false;
      }

      charsWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<byte> utf8Destination,
      out int bytesWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      bytesWritten = 0;

      if (!_offsetDateTime.TryFormat(utf8Destination, out var odtWritten, format, provider))
      {
         return false;
      }

      var pos = odtWritten;

      if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'[')
          || !TimeSpanFormatHelpers.TryWriteAscii(utf8Destination, ref pos, Zone.Id.AsSpan())
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)']'))
      {
         return false;
      }

      bytesWritten = pos;
      return true;
   }
}
