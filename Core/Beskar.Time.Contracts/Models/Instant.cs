using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 16-byte point on the UTC global timeline with nanosecond precision across <c>0001-01-01T00:00:00Z</c> through <c>9999-12-31T23:59:59.999999999Z</c>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(InstantJsonConverter))]
public readonly record struct Instant :
   IComparable<Instant>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<Instant>,
   IUtf8SpanParsable<Instant>
{
   private readonly long _nanoOfDay;
   private readonly int _daysSinceUnixEpoch;

   /// <summary>Unix epoch instant (<c>1970-01-01T00:00:00Z</c>, equal to <see langword="default"/>).</summary>
   public static Instant UnixEpoch => default;

   /// <summary>Minimum representable instant (<c>0001-01-01T00:00:00Z</c>).</summary>
   public static Instant MinValue { get; } = new(TimeConstants.MinUnixEpochDay, 0L);

   /// <summary>Maximum representable instant (<c>9999-12-31T23:59:59.999999999Z</c>).</summary>
   public static Instant MaxValue { get; } = new(TimeConstants.MaxUnixEpochDay, TimeConstants.NanosecondsPerDay - 1L);

   internal Instant(int daysSinceUnixEpoch, long nanoOfDay)
   {
      _daysSinceUnixEpoch = daysSinceUnixEpoch;
      _nanoOfDay = nanoOfDay;
   }

   internal int DaysSinceUnixEpoch => _daysSinceUnixEpoch;

   internal long NanoOfDay => _nanoOfDay;

   /// <summary>Gets the exact nanoseconds elapsed since <c>1970-01-01T00:00:00Z</c> as an <see cref="Int128"/>.</summary>
   public Int128 ToUnixTimeNanoseconds()
      => ((Int128)_daysSinceUnixEpoch * TimeConstants.NanosecondsPerDay) + _nanoOfDay;

   /// <summary>Gets the floored 100-nanosecond ticks elapsed since <c>1970-01-01T00:00:00Z</c>.</summary>
   public long ToUnixTimeTicks()
      => (_daysSinceUnixEpoch * TimeConstants.TicksPerDay) + (_nanoOfDay / TimeConstants.NanosecondsPerTick);

   /// <summary>Gets the floored microseconds elapsed since <c>1970-01-01T00:00:00Z</c>.</summary>
   public long ToUnixTimeMicroseconds()
      => (_daysSinceUnixEpoch * TimeConstants.MicrosecondsPerDay) + (_nanoOfDay / TimeConstants.NanosecondsPerMicrosecond);

   /// <summary>Gets the floored milliseconds elapsed since <c>1970-01-01T00:00:00Z</c>.</summary>
   public long ToUnixTimeMilliseconds()
      => (_daysSinceUnixEpoch * TimeConstants.MillisecondsPerDay) + (_nanoOfDay / TimeConstants.NanosecondsPerMillisecond);

   /// <summary>Gets the floored whole seconds elapsed since <c>1970-01-01T00:00:00Z</c>.</summary>
   public long ToUnixTimeSeconds()
      => (_daysSinceUnixEpoch * (long)TimeConstants.SecondsPerDay) + (_nanoOfDay / TimeConstants.NanosecondsPerSecond);

   /// <summary>Creates an <see cref="Instant"/> from UTC calendar and clock components.</summary>
   public static Instant FromUtc(
      int year,
      int month,
      int day,
      int hour = 0,
      int minute = 0,
      int second = 0,
      int millisecond = 0,
      int microsecond = 0,
      int nanosecond = 0)
   {
      var date = new LocalDate(year, month, day);
      var time = new LocalTime(hour, minute, second, millisecond, microsecond, nanosecond);
      return new Instant(date.DayNumber - TimeConstants.UnixEpochDayNumber, time.NanosecondOfDay);
   }

   /// <summary>Creates an <see cref="Instant"/> from whole Unix seconds.</summary>
   public static Instant FromUnixTimeSeconds(long seconds)
   {
      var days = IsoCalendarMath.FloorDivRem(seconds, TimeConstants.SecondsPerDay, out var remSec);
      return FromValidatedDaysAndNano(days, remSec * TimeConstants.NanosecondsPerSecond);
   }

   /// <summary>Creates an <see cref="Instant"/> from Unix milliseconds.</summary>
   public static Instant FromUnixTimeMilliseconds(long milliseconds)
   {
      var days = IsoCalendarMath.FloorDivRem(milliseconds, TimeConstants.MillisecondsPerDay, out var remMs);
      return FromValidatedDaysAndNano(days, remMs * TimeConstants.NanosecondsPerMillisecond);
   }

   /// <summary>Creates an <see cref="Instant"/> from Unix microseconds.</summary>
   public static Instant FromUnixTimeMicroseconds(long microseconds)
   {
      var days = IsoCalendarMath.FloorDivRem(microseconds, TimeConstants.MicrosecondsPerDay, out var remUs);
      return FromValidatedDaysAndNano(days, remUs * TimeConstants.NanosecondsPerMicrosecond);
   }

   /// <summary>Creates an <see cref="Instant"/> from Unix 100-nanosecond ticks.</summary>
   public static Instant FromUnixTimeTicks(long ticks)
   {
      var days = IsoCalendarMath.FloorDivRem(ticks, TimeConstants.TicksPerDay, out var remTicks);
      return FromValidatedDaysAndNano(days, remTicks * TimeConstants.NanosecondsPerTick);
   }

   /// <summary>Creates an <see cref="Instant"/> from Unix nanoseconds.</summary>
   public static Instant FromUnixTimeNanoseconds(Int128 nanoseconds)
   {
      var days = IsoCalendarMath.FloorDivRem(nanoseconds, TimeConstants.NanosecondsPerDay, out var remNano);

      if (days < TimeConstants.MinUnixEpochDay || days > TimeConstants.MaxUnixEpochDay)
      {
         throw new ArgumentOutOfRangeException(nameof(nanoseconds), "Instant nanoseconds fell outside 0001-01-01..9999-12-31.");
      }

      return new Instant((int)days, remNano);
   }

   /// <summary>Creates an <see cref="Instant"/> from a UTC <see cref="DateTime"/> (rejecting Local or Unspecified kinds).</summary>
   public static Instant FromDateTimeUtc(DateTime utcDateTime)
   {
      if (utcDateTime.Kind != DateTimeKind.Utc)
      {
         throw new ArgumentException("DateTime.Kind must be DateTimeKind.Utc.", nameof(utcDateTime));
      }

      return FromUnixTimeTicks(utcDateTime.Ticks - TimeConstants.UnixEpochBclTicks);
   }

   /// <summary>Creates an <see cref="Instant"/> from a <see cref="DateTimeOffset"/>.</summary>
   public static Instant FromDateTimeOffset(DateTimeOffset dateTimeOffset)
      => FromUnixTimeTicks(dateTimeOffset.UtcTicks - TimeConstants.UnixEpochBclTicks);

   /// <summary>Converts this instant to a UTC <see cref="DateTime"/> (truncating sub-100ns precision).</summary>
   public DateTime ToDateTimeUtc()
      => new(ToUnixTimeTicks() + TimeConstants.UnixEpochBclTicks, DateTimeKind.Utc);

   /// <summary>Converts this instant to a UTC <see cref="DateTimeOffset"/> (truncating sub-100ns precision).</summary>
   public DateTimeOffset ToDateTimeOffset()
      => new(ToUnixTimeTicks() + TimeConstants.UnixEpochBclTicks, TimeSpan.Zero);

   /// <summary>Attempts to project this instant onto an <see cref="OffsetDateTime"/> with the specified UTC <paramref name="offset"/> without throwing.</summary>
   public Result<OffsetDateTime, TimeError> TryWithOffset(UtcOffset offset)
   {
      var nano = _nanoOfDay + offset.TotalNanoseconds;
      var dayAdjust = 0;

      if (nano < 0)
      {
         nano += TimeConstants.NanosecondsPerDay;
         dayAdjust = -1;
      }
      else if (nano >= TimeConstants.NanosecondsPerDay)
      {
         nano -= TimeConstants.NanosecondsPerDay;
         dayAdjust = 1;
      }

      var dayNumber = _daysSinceUnixEpoch + TimeConstants.UnixEpochDayNumber + dayAdjust;

      if (dayNumber < TimeConstants.MinDayNumber || dayNumber > TimeConstants.MaxDayNumber)
      {
         return new Result<OffsetDateTime, TimeError>(TimeError.Overflow("Applying UTC offset pushed the local date outside 0001-01-01..9999-12-31."));
      }

      return new Result<OffsetDateTime, TimeError>(new OffsetDateTime(new LocalDate(dayNumber), new LocalTime(nano), offset));
   }

   /// <summary>Projects this instant onto an <see cref="OffsetDateTime"/> with the specified UTC <paramref name="offset"/>.</summary>
   public OffsetDateTime WithOffset(UtcOffset offset)
   {
      var result = TryWithOffset(offset);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Projects this instant into UTC as a <see cref="ZonedDateTime"/>.</summary>
   public ZonedDateTime InUtc() => new(this, DateTimeZone.Utc);

   /// <summary>Attempts to project this instant into the specified <paramref name="zone"/> without throwing on calendar date overflow.</summary>
   public Result<ZonedDateTime, TimeError> TryInZone(DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(zone);

      var offset = zone.GetUtcOffset(this);
      var offsetResult = TryWithOffset(offset);

      if (offsetResult.Failed)
      {
         return new Result<ZonedDateTime, TimeError>(offsetResult.Error);
      }

      return new Result<ZonedDateTime, TimeError>(new ZonedDateTime(offsetResult.Success, zone));
   }

   /// <summary>Projects this instant into the specified <paramref name="zone"/>.</summary>
   public ZonedDateTime InZone(DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return new ZonedDateTime(this, zone);
   }

   /// <summary>Returns the UTC calendar date of this instant.</summary>
   public LocalDate ToUtcDate() => new(_daysSinceUnixEpoch + TimeConstants.UnixEpochDayNumber);

   /// <summary>Returns the UTC clock time of this instant.</summary>
   public LocalTime ToUtcTime() => new(_nanoOfDay);

   /// <summary>Returns the UTC local date and time of this instant.</summary>
   public LocalDateTime ToUtcDateTime() => new(ToUtcDate(), ToUtcTime());

   /// <summary>Attempts to add <paramref name="duration"/> to this instant without throwing.</summary>
   public Result<Instant, TimeError> TryPlus(Duration duration)
   {
      var nano = _nanoOfDay + duration.NanoOfFloorDay;
      var carry = 0L;

      if (nano >= TimeConstants.NanosecondsPerDay)
      {
         nano -= TimeConstants.NanosecondsPerDay;
         carry = 1L;
      }

      var days = (long)_daysSinceUnixEpoch + duration.FloorDays + carry;

      if (days < TimeConstants.MinUnixEpochDay || days > TimeConstants.MaxUnixEpochDay)
      {
         return new Result<Instant, TimeError>(TimeError.Overflow("Instant arithmetic exceeded 0001-01-01..9999-12-31."));
      }

      return new Result<Instant, TimeError>(new Instant((int)days, nano));
   }

   /// <summary>Attempts to subtract <paramref name="duration"/> from this instant without throwing.</summary>
   public Result<Instant, TimeError> TryMinus(Duration duration)
   {
      var nano = _nanoOfDay - duration.NanoOfFloorDay;
      var borrow = 0L;

      if (nano < 0)
      {
         nano += TimeConstants.NanosecondsPerDay;
         borrow = 1L;
      }

      var days = (long)_daysSinceUnixEpoch - duration.FloorDays - borrow;

      if (days < TimeConstants.MinUnixEpochDay || days > TimeConstants.MaxUnixEpochDay)
      {
         return new Result<Instant, TimeError>(TimeError.Overflow("Instant subtraction exceeded 0001-01-01..9999-12-31."));
      }

      return new Result<Instant, TimeError>(new Instant((int)days, nano));
   }

   /// <summary>Returns a new instant advanced by <paramref name="duration"/>.</summary>
   public Instant Plus(Duration duration)
   {
      var result = TryPlus(duration);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Returns a new instant moved backward by <paramref name="duration"/>.</summary>
   public Instant Minus(Duration duration)
   {
      var result = TryMinus(duration);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Returns the elapsed <see cref="Duration"/> from <paramref name="other"/> to this instant.</summary>
   public Duration Minus(Instant other)
   {
      var nano = _nanoOfDay - other._nanoOfDay;
      var borrow = 0;

      if (nano < 0)
      {
         nano += TimeConstants.NanosecondsPerDay;
         borrow = 1;
      }

      return new Duration(_daysSinceUnixEpoch - other._daysSinceUnixEpoch - borrow, nano);
   }

   /// <summary>Returns a new instant advanced by <paramref name="seconds"/>.</summary>
   public Instant PlusSeconds(long seconds) => Plus(Duration.FromSeconds(seconds));

   /// <summary>Returns a new instant advanced by <paramref name="milliseconds"/>.</summary>
   public Instant PlusMilliseconds(long milliseconds) => Plus(Duration.FromMilliseconds(milliseconds));

   /// <summary>Returns a new instant advanced by <paramref name="minutes"/>.</summary>
   public Instant PlusMinutes(long minutes) => Plus(Duration.FromMinutes(minutes));

   /// <summary>Returns a new instant advanced by <paramref name="hours"/>.</summary>
   public Instant PlusHours(long hours) => Plus(Duration.FromHours(hours));

   /// <summary>Returns a new instant advanced by <paramref name="days"/> standard 24-hour days.</summary>
   public Instant PlusDays(int days) => Plus(Duration.FromDays(days));

   /// <summary>Floors this instant down to the nearest multiple of a strictly positive <paramref name="bucketSize"/> relative to Unix epoch.</summary>
   public Instant FloorTo(Duration bucketSize)
   {
      if (!bucketSize.IsPositive)
      {
         throw new ArgumentOutOfRangeException(nameof(bucketSize), "Bucket size must be strictly positive.");
      }

      var bucketNanos = bucketSize.TotalNanoseconds;
      var instantNanos = ToUnixTimeNanoseconds();
      var rem = instantNanos % bucketNanos;

      if (rem < 0)
      {
         rem += bucketNanos;
      }

      return FromUnixTimeNanoseconds(instantNanos - rem);
   }

   /// <summary>Ceilings this instant up to the nearest multiple of a strictly positive <paramref name="bucketSize"/> relative to Unix epoch.</summary>
   public Instant CeilingTo(Duration bucketSize)
   {
      if (!bucketSize.IsPositive)
      {
         throw new ArgumentOutOfRangeException(nameof(bucketSize), "Bucket size must be strictly positive.");
      }

      var bucketNanos = bucketSize.TotalNanoseconds;
      var instantNanos = ToUnixTimeNanoseconds();
      var rem = instantNanos % bucketNanos;

      if (rem == 0)
      {
         return this;
      }

      if (rem < 0)
      {
         rem += bucketNanos;
      }

      return FromUnixTimeNanoseconds(instantNanos + (bucketNanos - rem));
   }

   /// <summary>Returns the earlier of two instants.</summary>
   public static Instant Min(Instant left, Instant right) => left <= right ? left : right;

   /// <summary>Returns the later of two instants.</summary>
   public static Instant Max(Instant left, Instant right) => left >= right ? left : right;

   /// <summary>Adds a duration to an instant.</summary>
   public static Instant operator +(Instant instant, Duration duration) => instant.Plus(duration);

   /// <summary>Subtracts a duration from an instant.</summary>
   public static Instant operator -(Instant instant, Duration duration) => instant.Minus(duration);

   /// <summary>Computes the signed duration between two instants.</summary>
   public static Duration operator -(Instant left, Instant right) => left.Minus(right);

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes <paramref name="right"/>.</summary>
   public static bool operator <(Instant left, Instant right) => left.CompareTo(right) < 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> precedes or equals <paramref name="right"/>.</summary>
   public static bool operator <=(Instant left, Instant right) => left.CompareTo(right) <= 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows <paramref name="right"/>.</summary>
   public static bool operator >(Instant left, Instant right) => left.CompareTo(right) > 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> follows or equals <paramref name="right"/>.</summary>
   public static bool operator >=(Instant left, Instant right) => left.CompareTo(right) >= 0;

   /// <inheritdoc />
   public int CompareTo(Instant other)
   {
      var dayCmp = _daysSinceUnixEpoch.CompareTo(other._daysSinceUnixEpoch);
      return dayCmp != 0 ? dayCmp : _nanoOfDay.CompareTo(other._nanoOfDay);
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

      throw new FormatException("Instant formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;
      var fmt = format.IsEmpty ? 'G' : char.ToUpperInvariant(format[0]);

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'S'))
      {
         throw new FormatException($"Unsupported Instant format specifier '{new string(format)}'.");
      }

      IsoCalendarMath.CivilFromDays(_daysSinceUnixEpoch + TimeConstants.UnixEpochDayNumber, out var year, out var month, out var day);
      var rem = _nanoOfDay;
      var hour = (int)(rem / TimeConstants.NanosecondsPerHour);
      rem -= hour * TimeConstants.NanosecondsPerHour;
      var minute = (int)(rem / TimeConstants.NanosecondsPerMinute);
      rem -= minute * TimeConstants.NanosecondsPerMinute;
      var second = (int)(rem / TimeConstants.NanosecondsPerSecond);
      var nanos = (int)(rem - (second * TimeConstants.NanosecondsPerSecond));

      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteFourDigits(destination, ref pos, year)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, month)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, day)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'T')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, hour)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, minute)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, second))
      {
         return false;
      }

      if (fmt != 'S' && !TimeSpanFormatHelpers.TryWriteFractionalNanoseconds(destination, ref pos, nanos, fixedNineDigits: fmt == 'O'))
      {
         return false;
      }

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'Z'))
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
      var fmt = format.IsEmpty ? 'G' : char.ToUpperInvariant(format[0]);

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'S'))
      {
         throw new FormatException($"Unsupported Instant format specifier '{new string(format)}'.");
      }

      IsoCalendarMath.CivilFromDays(_daysSinceUnixEpoch + TimeConstants.UnixEpochDayNumber, out var year, out var month, out var day);
      var rem = _nanoOfDay;
      var hour = (int)(rem / TimeConstants.NanosecondsPerHour);
      rem -= hour * TimeConstants.NanosecondsPerHour;
      var minute = (int)(rem / TimeConstants.NanosecondsPerMinute);
      rem -= minute * TimeConstants.NanosecondsPerMinute;
      var second = (int)(rem / TimeConstants.NanosecondsPerSecond);
      var nanos = (int)(rem - (second * TimeConstants.NanosecondsPerSecond));

      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteFourDigits(utf8Destination, ref pos, year)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, month)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, day)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'T')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, hour)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, minute)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, second))
      {
         return false;
      }

      if (fmt != 'S' && !TimeSpanFormatHelpers.TryWriteFractionalNanoseconds(utf8Destination, ref pos, nanos, fixedNineDigits: fmt == 'O'))
      {
         return false;
      }

      if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'Z'))
      {
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static Instant Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static Instant Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      var parsed = TryParseResult(s);

      if (parsed.HasValue)
      {
         return parsed.Success;
      }

      throw new FormatException(parsed.Error.Message);
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out Instant result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Instant result)
   {
      var parsed = TryParseResult(s);

      if (parsed.HasValue)
      {
         result = parsed.Success;
         return true;
      }

      result = default;
      return false;
   }

   /// <summary>Parses an RFC 3339 / ISO-8601 timestamp with mandatory <c>Z</c> or explicit UTC offset into an <see cref="Instant"/>.</summary>
   public static Result<Instant, TimeError> TryParseResult(ReadOnlySpan<char> input)
   {
      var offsetResult = OffsetDateTime.TryParseResult(input);

      if (offsetResult.Failed)
      {
         return new Result<Instant, TimeError>(offsetResult.Error);
      }

      return offsetResult.Success.TryToInstant();
   }

   /// <inheritdoc />
   public static Instant Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 Instant format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Instant result)
   {
      result = default;

      if (utf8Text.IsEmpty || utf8Text.Length > 64)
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

   private static Instant FromValidatedDaysAndNano(long daysSinceUnixEpoch, long nanoOfDay)
   {
      if (daysSinceUnixEpoch < TimeConstants.MinUnixEpochDay || daysSinceUnixEpoch > TimeConstants.MaxUnixEpochDay)
      {
         throw new ArgumentOutOfRangeException(nameof(daysSinceUnixEpoch), "Instant fell outside 0001-01-01..9999-12-31.");
      }

      return new Instant((int)daysSinceUnixEpoch, nanoOfDay);
   }
}
