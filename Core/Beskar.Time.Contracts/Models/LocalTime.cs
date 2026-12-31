using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 8-byte wall-clock time of day with nanosecond precision (<c>00:00:00</c> through <c>23:59:59.999999999</c>).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(LocalTimeJsonConverter))]
public readonly record struct LocalTime :
   IComparable<LocalTime>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<LocalTime>,
   IUtf8SpanParsable<LocalTime>
{
   private readonly long _nanosecondsSinceMidnight;

   /// <summary>Midnight (<c>00:00:00</c>, equal to <see langword="default"/>).</summary>
   public static LocalTime Midnight => default;

   /// <summary>Minimum time of day (<c>00:00:00</c>).</summary>
   public static LocalTime MinValue => default;

   /// <summary>Noon (<c>12:00:00</c>).</summary>
   public static LocalTime Noon { get; } = new(12L * TimeConstants.NanosecondsPerHour);

   /// <summary>Maximum time of day (<c>23:59:59.999999999</c>).</summary>
   public static LocalTime MaxValue { get; } = new(TimeConstants.NanosecondsPerDay - 1L);

   /// <summary>Initializes a <see cref="LocalTime"/> from clock components.</summary>
   public LocalTime(
      int hour,
      int minute,
      int second = 0,
      int millisecond = 0,
      int microsecond = 0,
      int nanosecond = 0)
   {
      if (hour < 0 || hour > 23)
      {
         throw new ArgumentOutOfRangeException(nameof(hour), hour, "Hour must be between 0 and 23.");
      }

      if (minute < 0 || minute > 59)
      {
         throw new ArgumentOutOfRangeException(nameof(minute), minute, "Minute must be between 0 and 59.");
      }

      if (second < 0 || second > 59)
      {
         throw new ArgumentOutOfRangeException(nameof(second), second, "Second must be between 0 and 59.");
      }

      if (millisecond < 0 || millisecond > 999)
      {
         throw new ArgumentOutOfRangeException(nameof(millisecond), millisecond, "Millisecond must be between 0 and 999.");
      }

      if (microsecond < 0 || microsecond > 999)
      {
         throw new ArgumentOutOfRangeException(nameof(microsecond), microsecond, "Microsecond must be between 0 and 999.");
      }

      if (nanosecond < 0 || nanosecond > 999)
      {
         throw new ArgumentOutOfRangeException(nameof(nanosecond), nanosecond, "Nanosecond must be between 0 and 999.");
      }

      _nanosecondsSinceMidnight = (hour * TimeConstants.NanosecondsPerHour)
         + (minute * TimeConstants.NanosecondsPerMinute)
         + (second * TimeConstants.NanosecondsPerSecond)
         + (millisecond * TimeConstants.NanosecondsPerMillisecond)
         + (microsecond * TimeConstants.NanosecondsPerMicrosecond)
         + nanosecond;
   }

   internal LocalTime(long nanosecondsSinceMidnight)
   {
      _nanosecondsSinceMidnight = nanosecondsSinceMidnight;
   }

   /// <summary>Gets total nanoseconds elapsed since midnight.</summary>
   public long NanosecondOfDay => _nanosecondsSinceMidnight;

   /// <summary>Gets total 100-nanosecond ticks elapsed since midnight.</summary>
   public long TickOfDay => _nanosecondsSinceMidnight / TimeConstants.NanosecondsPerTick;

   /// <summary>Gets the hour of day (0..23).</summary>
   public int Hour => (int)(_nanosecondsSinceMidnight / TimeConstants.NanosecondsPerHour);

   /// <summary>Gets the minute of hour (0..59).</summary>
   public int Minute => (int)((_nanosecondsSinceMidnight % TimeConstants.NanosecondsPerHour) / TimeConstants.NanosecondsPerMinute);

   /// <summary>Gets the second of minute (0..59).</summary>
   public int Second => (int)((_nanosecondsSinceMidnight % TimeConstants.NanosecondsPerMinute) / TimeConstants.NanosecondsPerSecond);

   /// <summary>Gets the millisecond component (0..999).</summary>
   public int Millisecond => (int)((_nanosecondsSinceMidnight % TimeConstants.NanosecondsPerSecond) / TimeConstants.NanosecondsPerMillisecond);

   /// <summary>Gets the microsecond component within the millisecond (0..999).</summary>
   public int Microsecond => (int)((_nanosecondsSinceMidnight % TimeConstants.NanosecondsPerMillisecond) / TimeConstants.NanosecondsPerMicrosecond);

   /// <summary>Gets the nanosecond component within the microsecond (0..999).</summary>
   public int Nanosecond => (int)(_nanosecondsSinceMidnight % TimeConstants.NanosecondsPerMicrosecond);

   /// <summary>Gets the sub-second nanoseconds component (0..999,999,999).</summary>
   public int NanosecondOfSecond => (int)(_nanosecondsSinceMidnight % TimeConstants.NanosecondsPerSecond);

   /// <summary>Creates a <see cref="LocalTime"/> from exact nanoseconds since midnight.</summary>
   public static LocalTime FromNanosecondsSinceMidnight(long nanoseconds)
   {
      if (nanoseconds < 0 || nanoseconds >= TimeConstants.NanosecondsPerDay)
      {
         throw new ArgumentOutOfRangeException(nameof(nanoseconds), nanoseconds, "Nanoseconds must be in [0, 86,400,000,000,000).");
      }

      return new LocalTime(nanoseconds);
   }

   /// <summary>Attempts to create a <see cref="LocalTime"/> without throwing.</summary>
   public static Result<LocalTime, TimeError> TryCreate(int hour, int minute, int second = 0, int nanosecondOfSecond = 0)
   {
      if (hour < 0 || hour > 23 || minute < 0 || minute > 59 || second < 0 || second > 59
          || nanosecondOfSecond < 0 || nanosecondOfSecond >= TimeConstants.NanosecondsPerSecond)
      {
         return new Result<LocalTime, TimeError>(TimeError.InvalidTime("Time components fell outside valid 24-hour clock bounds."));
      }

      var total = (hour * TimeConstants.NanosecondsPerHour)
         + (minute * TimeConstants.NanosecondsPerMinute)
         + (second * TimeConstants.NanosecondsPerSecond)
         + nanosecondOfSecond;

      return new Result<LocalTime, TimeError>(new LocalTime(total));
   }

   /// <summary>Creates a <see cref="LocalTime"/> from a BCL <see cref="TimeOnly"/>.</summary>
   public static LocalTime FromTimeOnly(TimeOnly timeOnly)
      => new(timeOnly.Ticks * TimeConstants.NanosecondsPerTick);

   /// <summary>Converts this time to a BCL <see cref="TimeOnly"/> (truncating sub-100ns precision).</summary>
   public TimeOnly ToTimeOnly() => new(TickOfDay);

   /// <summary>Adds hours wrapping modulo 24 hours.</summary>
   public LocalTime PlusHours(long hours) => PlusNanoseconds(checked((hours % TimeConstants.HoursPerDay) * TimeConstants.NanosecondsPerHour));

   /// <summary>Adds minutes wrapping modulo 24 hours.</summary>
   public LocalTime PlusMinutes(long minutes) => PlusNanoseconds(checked((minutes % TimeConstants.MinutesPerDay) * TimeConstants.NanosecondsPerMinute));

   /// <summary>Adds seconds wrapping modulo 24 hours.</summary>
   public LocalTime PlusSeconds(long seconds) => PlusNanoseconds(checked((seconds % TimeConstants.SecondsPerDay) * TimeConstants.NanosecondsPerSecond));

   /// <summary>Adds milliseconds wrapping modulo 24 hours.</summary>
   public LocalTime PlusMilliseconds(long milliseconds) => PlusNanoseconds(checked((milliseconds % TimeConstants.MillisecondsPerDay) * TimeConstants.NanosecondsPerMillisecond));

   /// <summary>Adds microseconds wrapping modulo 24 hours.</summary>
   public LocalTime PlusMicroseconds(long microseconds) => PlusNanoseconds(checked((microseconds % TimeConstants.MicrosecondsPerDay) * TimeConstants.NanosecondsPerMicrosecond));

   /// <summary>Adds nanoseconds wrapping modulo 24 hours.</summary>
   public LocalTime PlusNanoseconds(long nanoseconds)
   {
      var rem = (_nanosecondsSinceMidnight + (nanoseconds % TimeConstants.NanosecondsPerDay)) % TimeConstants.NanosecondsPerDay;

      if (rem < 0)
      {
         rem += TimeConstants.NanosecondsPerDay;
      }

      return new LocalTime(rem);
   }

   /// <summary>Adds a <see cref="Duration"/> wrapping modulo 24 hours.</summary>
   public LocalTime Plus(Duration duration) => PlusNanoseconds(duration.NanoOfFloorDay);

   /// <summary>Adds a <see cref="Duration"/> and reports the number of whole days carried across midnight.</summary>
   public LocalTime PlusWithDayCarry(Duration duration, out long daysCarried)
   {
      var sum = _nanosecondsSinceMidnight + duration.NanoOfFloorDay;
      var carry = 0L;

      if (sum >= TimeConstants.NanosecondsPerDay)
      {
         sum -= TimeConstants.NanosecondsPerDay;
         carry = 1L;
      }

      daysCarried = (long)duration.FloorDays + carry;
      return new LocalTime(sum);
   }

   /// <summary>Combines this time with <paramref name="date"/> into a <see cref="LocalDateTime"/>.</summary>
   public LocalDateTime On(LocalDate date) => new(date, this);

   /// <summary>Combines this time with <paramref name="offset"/> into an <see cref="OffsetTime"/>.</summary>
   public OffsetTime WithOffset(UtcOffset offset) => new(this, offset);

   /// <summary>Returns the earlier of two clock times.</summary>
   public static LocalTime Min(LocalTime left, LocalTime right) => left._nanosecondsSinceMidnight <= right._nanosecondsSinceMidnight ? left : right;

   /// <summary>Returns the later of two clock times.</summary>
   public static LocalTime Max(LocalTime left, LocalTime right) => left._nanosecondsSinceMidnight >= right._nanosecondsSinceMidnight ? left : right;

   /// <summary>Returns the signed elapsed duration between two times on the same day.</summary>
   public static Duration operator -(LocalTime left, LocalTime right)
      => Duration.FromNanoseconds(left._nanosecondsSinceMidnight - right._nanosecondsSinceMidnight);

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is earlier in the day than <paramref name="right"/>.</summary>
   public static bool operator <(LocalTime left, LocalTime right) => left._nanosecondsSinceMidnight < right._nanosecondsSinceMidnight;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is earlier than or equal to <paramref name="right"/>.</summary>
   public static bool operator <=(LocalTime left, LocalTime right) => left._nanosecondsSinceMidnight <= right._nanosecondsSinceMidnight;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is later in the day than <paramref name="right"/>.</summary>
   public static bool operator >(LocalTime left, LocalTime right) => left._nanosecondsSinceMidnight > right._nanosecondsSinceMidnight;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is later than or equal to <paramref name="right"/>.</summary>
   public static bool operator >=(LocalTime left, LocalTime right) => left._nanosecondsSinceMidnight >= right._nanosecondsSinceMidnight;

   /// <inheritdoc />
   public int CompareTo(LocalTime other) => _nanosecondsSinceMidnight.CompareTo(other._nanosecondsSinceMidnight);

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[24];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("LocalTime formatting exceeded buffer capacity.");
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

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'S' or 'M'))
      {
         throw new FormatException($"Unsupported LocalTime format specifier '{new string(format)}'.");
      }

      var rem = _nanosecondsSinceMidnight;
      var hour = (int)(rem / TimeConstants.NanosecondsPerHour);
      rem -= hour * TimeConstants.NanosecondsPerHour;
      var minute = (int)(rem / TimeConstants.NanosecondsPerMinute);
      rem -= minute * TimeConstants.NanosecondsPerMinute;
      var second = (int)(rem / TimeConstants.NanosecondsPerSecond);
      var nanos = (int)(rem - (second * TimeConstants.NanosecondsPerSecond));

      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, hour)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, minute))
      {
         return false;
      }

      if (fmt == 'M')
      {
         charsWritten = pos;
         return true;
      }

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, second))
      {
         return false;
      }

      if (fmt != 'S' && !TimeSpanFormatHelpers.TryWriteFractionalNanoseconds(destination, ref pos, nanos, fixedNineDigits: fmt == 'O'))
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

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'S' or 'M'))
      {
         throw new FormatException($"Unsupported LocalTime format specifier '{new string(format)}'.");
      }

      var rem = _nanosecondsSinceMidnight;
      var hour = (int)(rem / TimeConstants.NanosecondsPerHour);
      rem -= hour * TimeConstants.NanosecondsPerHour;
      var minute = (int)(rem / TimeConstants.NanosecondsPerMinute);
      rem -= minute * TimeConstants.NanosecondsPerMinute;
      var second = (int)(rem / TimeConstants.NanosecondsPerSecond);
      var nanos = (int)(rem - (second * TimeConstants.NanosecondsPerSecond));

      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, hour)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, minute))
      {
         return false;
      }

      if (fmt == 'M')
      {
         bytesWritten = pos;
         return true;
      }

      if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, second))
      {
         return false;
      }

      if (fmt != 'S' && !TimeSpanFormatHelpers.TryWriteFractionalNanoseconds(utf8Destination, ref pos, nanos, fixedNineDigits: fmt == 'O'))
      {
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static LocalTime Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static LocalTime Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 LocalTime format (expected HH:mm[:ss[.fffffffff]]).");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out LocalTime result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out LocalTime result)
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
   public static LocalTime Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 LocalTime format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out LocalTime result)
   {
      result = default;

      if (utf8Text.Length < 5 || utf8Text.Length > 24)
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

   internal static bool TryParsePrefix(ReadOnlySpan<char> s, ref int index, out LocalTime time)
   {
      time = default;

      if (s.Length - index < 5 || s[index + 2] != ':')
      {
         return false;
      }

      if (!TimeSpanFormatHelpers.TryParseTwoDigits(s, index, out var hour)
          || !TimeSpanFormatHelpers.TryParseTwoDigits(s, index + 3, out var minute))
      {
         return false;
      }

      var pos = index + 5;
      var second = 0;
      var nanos = 0;

      if (pos < s.Length && s[pos] == ':')
      {
         pos++;

         if (!TimeSpanFormatHelpers.TryParseTwoDigits(s, pos, out second))
         {
            return false;
         }

         pos += 2;

         if (pos < s.Length && (s[pos] == '.' || s[pos] == ','))
         {
            if (!TimeSpanFormatHelpers.TryParseFractionalNanoseconds(s, ref pos, out nanos))
            {
               return false;
            }
         }
      }

      if (hour > 23 || minute > 59 || second > 59)
      {
         return false;
      }

      var total = (hour * TimeConstants.NanosecondsPerHour)
         + (minute * TimeConstants.NanosecondsPerMinute)
         + (second * TimeConstants.NanosecondsPerSecond)
         + nanos;

      index = pos;
      time = new LocalTime(total);
      return true;
   }
}
