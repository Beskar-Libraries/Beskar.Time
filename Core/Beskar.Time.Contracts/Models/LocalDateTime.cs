using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 16-byte wall-clock date and time with nanosecond precision and no time zone or UTC offset.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(LocalDateTimeJsonConverter))]
public readonly record struct LocalDateTime :
   IComparable<LocalDateTime>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<LocalDateTime>,
   IUtf8SpanParsable<LocalDateTime>
{
   private readonly LocalTime _time;
   private readonly LocalDate _date;

   /// <summary>Minimum supported local date and time (<c>0001-01-01T00:00:00</c>, equal to <see langword="default"/>).</summary>
   public static LocalDateTime MinValue => default;

   /// <summary>Maximum supported local date and time (<c>9999-12-31T23:59:59.999999999</c>).</summary>
   public static LocalDateTime MaxValue { get; } = new(LocalDate.MaxValue, LocalTime.MaxValue);

   /// <summary>Initializes a <see cref="LocalDateTime"/> from a <see cref="LocalDate"/> and <see cref="LocalTime"/>.</summary>
   public LocalDateTime(LocalDate date, LocalTime time)
   {
      _date = date;
      _time = time;
   }

   /// <summary>Initializes a <see cref="LocalDateTime"/> from calendar and clock components.</summary>
   public LocalDateTime(
      int year,
      int month,
      int day,
      int hour = 0,
      int minute = 0,
      int second = 0,
      int millisecond = 0,
      int microsecond = 0,
      int nanosecond = 0)
      : this(new LocalDate(year, month, day), new LocalTime(hour, minute, second, millisecond, microsecond, nanosecond))
   {
   }

   /// <summary>Gets the calendar date component.</summary>
   public LocalDate Date => _date;

   /// <summary>Gets the clock time-of-day component.</summary>
   public LocalTime TimeOfDay => _time;

   /// <summary>Gets the proleptic Gregorian year.</summary>
   public int Year => _date.Year;

   /// <summary>Gets the month of year (1..12).</summary>
   public int Month => _date.Month;

   /// <summary>Gets the day of month (1..31).</summary>
   public int Day => _date.Day;

   /// <summary>Gets the ISO-8601 day of week.</summary>
   public IsoDayOfWeek DayOfWeek => _date.DayOfWeek;

   /// <summary>Gets the 1-based day of year (1..366).</summary>
   public int DayOfYear => _date.DayOfYear;

   /// <summary>Gets the hour of day (0..23).</summary>
   public int Hour => _time.Hour;

   /// <summary>Gets the minute of hour (0..59).</summary>
   public int Minute => _time.Minute;

   /// <summary>Gets the second of minute (0..59).</summary>
   public int Second => _time.Second;

   /// <summary>Gets the millisecond component (0..999).</summary>
   public int Millisecond => _time.Millisecond;

   /// <summary>Gets the microsecond component (0..999).</summary>
   public int Microsecond => _time.Microsecond;

   /// <summary>Gets the nanosecond component within the microsecond (0..999).</summary>
   public int Nanosecond => _time.Nanosecond;

   /// <summary>Gets the sub-second nanoseconds component (0..999,999,999).</summary>
   public int NanosecondOfSecond => _time.NanosecondOfSecond;

   /// <summary>Creates a <see cref="LocalDateTime"/> from a BCL <see cref="DateTime"/> (preserving wall-clock fields).</summary>
   public static LocalDateTime FromDateTime(DateTime dateTime)
   {
      var date = LocalDate.FromDateTime(dateTime);
      var time = new LocalTime((dateTime.Ticks % TimeConstants.TicksPerDay) * TimeConstants.NanosecondsPerTick);
      return new LocalDateTime(date, time);
   }

   /// <summary>Converts this value to an <see cref="DateTimeKind.Unspecified"/> BCL <see cref="DateTime"/>.</summary>
   public DateTime ToDateTimeUnspecified()
      => new((_date.DayNumber * TimeConstants.TicksPerDay) + _time.TickOfDay, DateTimeKind.Unspecified);

   /// <summary>Returns a copy with a replaced <see cref="LocalDate"/>.</summary>
   public LocalDateTime WithDate(LocalDate date) => new(date, _time);

   /// <summary>Returns a copy with a replaced <see cref="LocalTime"/>.</summary>
   public LocalDateTime WithTime(LocalTime time) => new(_date, time);

   /// <summary>Adds calendar years.</summary>
   public LocalDateTime PlusYears(int years) => new(_date.PlusYears(years), _time);

   /// <summary>Adds calendar months.</summary>
   public LocalDateTime PlusMonths(int months) => new(_date.PlusMonths(months), _time);

   /// <summary>Adds calendar weeks.</summary>
   public LocalDateTime PlusWeeks(int weeks) => new(_date.PlusWeeks(weeks), _time);

   /// <summary>Adds calendar days.</summary>
   public LocalDateTime PlusDays(int days) => new(_date.PlusDays(days), _time);

   /// <summary>Adds exact clock hours with day carry.</summary>
   public LocalDateTime PlusHours(long hours) => Plus(Duration.FromHours(hours));

   /// <summary>Adds exact clock minutes with day carry.</summary>
   public LocalDateTime PlusMinutes(long minutes) => Plus(Duration.FromMinutes(minutes));

   /// <summary>Adds exact clock seconds with day carry.</summary>
   public LocalDateTime PlusSeconds(long seconds) => Plus(Duration.FromSeconds(seconds));

   /// <summary>Adds exact clock nanoseconds with day carry.</summary>
   public LocalDateTime PlusNanoseconds(long nanoseconds) => Plus(Duration.FromNanoseconds(nanoseconds));

   /// <summary>Adds a fixed <see cref="Duration"/> in wall-clock time without applying any time zone transitions.</summary>
   public LocalDateTime Plus(Duration duration)
   {
      var nextTime = _time.PlusWithDayCarry(duration, out var daysCarried);
      var nextDayNumber = (long)_date.DayNumber + daysCarried;

      if (nextDayNumber < TimeConstants.MinDayNumber || nextDayNumber > TimeConstants.MaxDayNumber)
      {
         throw new OverflowException("LocalDateTime duration addition exceeded 0001-01-01..9999-12-31.");
      }

      return new LocalDateTime(new LocalDate((int)nextDayNumber), nextTime);
   }

   /// <summary>Subtracts a fixed <see cref="Duration"/> in wall-clock time.</summary>
   public LocalDateTime Minus(Duration duration) => Plus(-duration);

   /// <summary>Adds a calendar-aware <see cref="Period"/> applying date units first and time units second.</summary>
   public LocalDateTime Plus(Period period)
   {
      var date = _date;

      if (period.Years != 0)
      {
         date = date.PlusYears(period.Years);
      }

      if (period.Months != 0)
      {
         date = date.PlusMonths(period.Months);
      }

      if (period.Weeks != 0)
      {
         date = date.PlusWeeks(period.Weeks);
      }

      if (period.Days != 0)
      {
         date = date.PlusDays(period.Days);
      }

      var result = new LocalDateTime(date, _time);

      if (period.HasTimeUnits)
      {
         result = result.Plus(period.ToTimeDuration());
      }

      return result;
   }

   /// <summary>Subtracts a calendar-aware <see cref="Period"/>.</summary>
   public LocalDateTime Minus(Period period) => Plus(-period);

   /// <summary>Combines this local date and time with an explicit <see cref="UtcOffset"/>.</summary>
   public OffsetDateTime WithOffset(UtcOffset offset) => new(_date, _time, offset);

   /// <summary>Interprets this local date and time as UTC.</summary>
   public ZonedDateTime InUtc() => new(WithOffset(UtcOffset.Zero), DateTimeZone.Utc);

   /// <summary>Maps this local date and time into <paramref name="zone"/> returning full ambiguity/gap classification.</summary>
   public ZoneLocalMapping InZone(DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return zone.MapLocal(this);
   }

   /// <summary>Resolves this local date and time strictly in <paramref name="zone"/>, throwing on skipped or ambiguous times.</summary>
   public ZonedDateTime InZoneStrictly(DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return zone.AtStrictly(this);
   }

   /// <summary>Resolves this local date and time leniently in <paramref name="zone"/>.</summary>
   public ZonedDateTime InZoneLeniently(DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return zone.AtLeniently(this);
   }

   /// <summary>Resolves this local date and time in <paramref name="zone"/> using an explicit <see cref="TransitionResolveMode"/>.</summary>
   public ZonedDateTime InZone(DateTimeZone zone, TransitionResolveMode resolveMode)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return zone.ResolveLocal(this, resolveMode);
   }

   /// <summary>Attempts to resolve this local date and time in <paramref name="zone"/> without throwing.</summary>
   public Result<ZonedDateTime, TimeError> TryInZone(DateTimeZone zone, TransitionResolveMode resolveMode = TransitionResolveMode.Strict)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return zone.MapLocal(this).TryResolve(resolveMode);
   }

   /// <summary>Returns the earlier of two local date-times.</summary>
   public static LocalDateTime Min(LocalDateTime left, LocalDateTime right) => left <= right ? left : right;

   /// <summary>Returns the later of two local date-times.</summary>
   public static LocalDateTime Max(LocalDateTime left, LocalDateTime right) => left >= right ? left : right;

   /// <summary>Adds a calendar <see cref="Period"/> to a <see cref="LocalDateTime"/>.</summary>
   public static LocalDateTime operator +(LocalDateTime value, Period period) => value.Plus(period);

   /// <summary>Subtracts a calendar <see cref="Period"/> from a <see cref="LocalDateTime"/>.</summary>
   public static LocalDateTime operator -(LocalDateTime value, Period period) => value.Minus(period);

   /// <summary>Adds a fixed <see cref="Duration"/> to a <see cref="LocalDateTime"/>.</summary>
   public static LocalDateTime operator +(LocalDateTime value, Duration duration) => value.Plus(duration);

   /// <summary>Subtracts a fixed <see cref="Duration"/> from a <see cref="LocalDateTime"/>.</summary>
   public static LocalDateTime operator -(LocalDateTime value, Duration duration) => value.Minus(duration);

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes <paramref name="right"/>.</summary>
   public static bool operator <(LocalDateTime left, LocalDateTime right) => left.CompareTo(right) < 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes or equals <paramref name="right"/>.</summary>
   public static bool operator <=(LocalDateTime left, LocalDateTime right) => left.CompareTo(right) <= 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows <paramref name="right"/>.</summary>
   public static bool operator >(LocalDateTime left, LocalDateTime right) => left.CompareTo(right) > 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows or equals <paramref name="right"/>.</summary>
   public static bool operator >=(LocalDateTime left, LocalDateTime right) => left.CompareTo(right) >= 0;

   /// <inheritdoc />
   public int CompareTo(LocalDateTime other)
   {
      var dateCmp = _date.CompareTo(other._date);
      return dateCmp != 0 ? dateCmp : _time.CompareTo(other._time);
   }

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[40];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("LocalDateTime formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;

      if (!_date.TryFormat(destination, out var dateWritten, "G".AsSpan(), provider))
      {
         return false;
      }

      var pos = dateWritten;

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'T'))
      {
         return false;
      }

      if (!_time.TryFormat(destination[pos..], out var timeWritten, format, provider))
      {
         return false;
      }

      charsWritten = pos + timeWritten;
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

      if (!_date.TryFormat(utf8Destination, out var dateWritten, "G".AsSpan(), provider))
      {
         return false;
      }

      var pos = dateWritten;

      if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'T'))
      {
         return false;
      }

      if (!_time.TryFormat(utf8Destination[pos..], out var timeWritten, format, provider))
      {
         return false;
      }

      bytesWritten = pos + timeWritten;
      return true;
   }

   /// <inheritdoc />
   public static LocalDateTime Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static LocalDateTime Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 LocalDateTime format.");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out LocalDateTime result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out LocalDateTime result)
   {
      var index = 0;

      if (TryParsePrefix(s, ref index, out result) && index == s.Length)
      {
         return true;
      }

      result = default;
      return false;
   }

   /// <inheritdoc />
   public static LocalDateTime Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 LocalDateTime format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out LocalDateTime result)
   {
      result = default;

      if (utf8Text.Length < 16 || utf8Text.Length > 40)
      {
         return false;
      }

      Span<char> chars = stackalloc char[utf8Text.Length];

      if (!TimeSpanFormatHelpers.TryCopyAsciiToChars(utf8Text, chars))
      {
         return false;
      }

      return TryParse(chars, provider, out result);
   }

   internal static bool TryParsePrefix(ReadOnlySpan<char> s, ref int index, out LocalDateTime value)
   {
      value = default;
      var pos = index;

      if (!LocalDate.TryParsePrefix(s, ref pos, out var date))
      {
         return false;
      }

      if (pos >= s.Length || s[pos] is not ('T' or 't' or ' '))
      {
         return false;
      }

      pos++;

      if (!LocalTime.TryParsePrefix(s, ref pos, out var time))
      {
         return false;
      }

      index = pos;
      value = new LocalDateTime(date, time);
      return true;
   }
}
