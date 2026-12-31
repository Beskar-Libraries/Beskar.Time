using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 16-byte (zero-padding) wall-clock date and time paired with an explicit <see cref="UtcOffset"/>.
/// Equality compares exact local fields and offset; use <see cref="InstantComparer"/> for timeline ordering.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(OffsetDateTimeJsonConverter))]
public readonly record struct OffsetDateTime :
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<OffsetDateTime>,
   IUtf8SpanParsable<OffsetDateTime>
{
   private readonly LocalTime _time;
   private readonly LocalDate _date;
   private readonly UtcOffset _offset;

   /// <summary>Comparer that orders and equates <see cref="OffsetDateTime"/> values by their underlying UTC <see cref="Instant"/>.</summary>
   public static OffsetDateTimeInstantComparer InstantComparer { get; } = new();

   /// <summary>Initializes an <see cref="OffsetDateTime"/> from date, time, and offset.</summary>
   public OffsetDateTime(LocalDate date, LocalTime time, UtcOffset offset)
   {
      _date = date;
      _time = time;
      _offset = offset;
   }

   /// <summary>Initializes an <see cref="OffsetDateTime"/> from a <see cref="LocalDateTime"/> and <see cref="UtcOffset"/>.</summary>
   public OffsetDateTime(LocalDateTime localDateTime, UtcOffset offset)
      : this(localDateTime.Date, localDateTime.TimeOfDay, offset)
   {
   }

   /// <summary>Gets the local calendar date.</summary>
   public LocalDate Date => _date;

   /// <summary>Gets the local clock time.</summary>
   public LocalTime TimeOfDay => _time;

   /// <summary>Gets the local date and time without offset.</summary>
   public LocalDateTime LocalDateTime => new(_date, _time);

   /// <summary>Gets the UTC offset.</summary>
   public UtcOffset Offset => _offset;

   /// <summary>Gets the year component.</summary>
   public int Year => _date.Year;

   /// <summary>Gets the month component (1..12).</summary>
   public int Month => _date.Month;

   /// <summary>Gets the day component (1..31).</summary>
   public int Day => _date.Day;

   /// <summary>Gets the ISO-8601 day of week.</summary>
   public IsoDayOfWeek DayOfWeek => _date.DayOfWeek;

   /// <summary>Gets the hour component (0..23).</summary>
   public int Hour => _time.Hour;

   /// <summary>Gets the minute component (0..59).</summary>
   public int Minute => _time.Minute;

   /// <summary>Gets the second component (0..59).</summary>
   public int Second => _time.Second;

   /// <summary>Gets the sub-second nanoseconds component (0..999,999,999).</summary>
   public int NanosecondOfSecond => _time.NanosecondOfSecond;

   /// <summary>Creates an <see cref="OffsetDateTime"/> from a BCL <see cref="DateTimeOffset"/>.</summary>
   public static OffsetDateTime FromDateTimeOffset(DateTimeOffset value)
   {
      var date = new LocalDate(value.Year, value.Month, value.Day);
      var time = new LocalTime((value.TimeOfDay.Ticks % TimeConstants.TicksPerDay) * TimeConstants.NanosecondsPerTick);
      var offset = UtcOffset.FromTimeSpan(value.Offset);
      return new OffsetDateTime(date, time, offset);
   }

   /// <summary>Attempts to convert this offset date-time into a UTC <see cref="Instant"/> without throwing.</summary>
   public Result<Instant, TimeError> TryToInstant()
   {
      var nano = _time.NanosecondOfDay - _offset.TotalNanoseconds;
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

      var daysSinceUnixEpoch = _date.DayNumber - TimeConstants.UnixEpochDayNumber + dayAdjust;

      if (daysSinceUnixEpoch < TimeConstants.MinUnixEpochDay || daysSinceUnixEpoch > TimeConstants.MaxUnixEpochDay)
      {
         return new Result<Instant, TimeError>(TimeError.OutOfRange("Applying UTC offset pushed the instant outside 0001-01-01..9999-12-31."));
      }

      return new Result<Instant, TimeError>(new Instant(daysSinceUnixEpoch, nano));
   }

   /// <summary>Converts this value to its exact UTC <see cref="Instant"/>.</summary>
   public Instant ToInstant()
   {
      var result = TryToInstant();

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Converts this value to a BCL <see cref="DateTimeOffset"/> (truncating sub-100ns precision).</summary>
   public DateTimeOffset ToDateTimeOffset()
   {
      if (_offset.Seconds != 0)
      {
         throw new InvalidOperationException("BCL DateTimeOffset only supports whole-minute UTC offsets.");
      }

      var ticks = (_date.DayNumber * TimeConstants.TicksPerDay) + _time.TickOfDay;
      return new DateTimeOffset(ticks, _offset.ToTimeSpan());
   }

   /// <summary>Returns the same instant expressed at <paramref name="newOffset"/>.</summary>
   public OffsetDateTime WithOffset(UtcOffset newOffset) => ToInstant().WithOffset(newOffset);

   /// <summary>Adds a fixed <see cref="Duration"/> along the timeline while keeping the same offset.</summary>
   public OffsetDateTime Plus(Duration duration) => ToInstant().Plus(duration).WithOffset(_offset);

   /// <summary>Subtracts a fixed <see cref="Duration"/> along the timeline while keeping the same offset.</summary>
   public OffsetDateTime Minus(Duration duration) => ToInstant().Minus(duration).WithOffset(_offset);

   /// <summary>Projects this value into a fixed-offset <see cref="ZonedDateTime"/>.</summary>
   public ZonedDateTime InFixedZone() => new(this, DateTimeZone.ForOffset(_offset));

   /// <summary>Adds a <see cref="Duration"/> preserving offset.</summary>
   public static OffsetDateTime operator +(OffsetDateTime value, Duration duration) => value.Plus(duration);

   /// <summary>Subtracts a <see cref="Duration"/> preserving offset.</summary>
   public static OffsetDateTime operator -(OffsetDateTime value, Duration duration) => value.Minus(duration);

   /// <summary>Computes the physical <see cref="Duration"/> elapsed between two <see cref="OffsetDateTime"/> values.</summary>
   public static Duration operator -(OffsetDateTime left, OffsetDateTime right) => left.ToInstant() - right.ToInstant();

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[48];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("OffsetDateTime formatting exceeded buffer capacity.");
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

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'R' or 'S'))
      {
         throw new FormatException($"Unsupported OffsetDateTime format specifier '{new string(format)}'.");
      }

      var timeFormat = fmt == 'O' ? "O".AsSpan() : (fmt == 'S' ? "S".AsSpan() : "G".AsSpan());

      if (!LocalDateTime.TryFormat(destination, out var ldtWritten, timeFormat, provider))
      {
         return false;
      }

      var offsetFormat = fmt == 'R' ? "Z".AsSpan() : "G".AsSpan();

      if (!_offset.TryFormat(destination[ldtWritten..], out var offWritten, offsetFormat, provider))
      {
         return false;
      }

      charsWritten = ldtWritten + offWritten;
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

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'R' or 'S'))
      {
         throw new FormatException($"Unsupported OffsetDateTime format specifier '{new string(format)}'.");
      }

      var timeFormat = fmt == 'O' ? "O".AsSpan() : (fmt == 'S' ? "S".AsSpan() : "G".AsSpan());

      if (!LocalDateTime.TryFormat(utf8Destination, out var ldtWritten, timeFormat, provider))
      {
         return false;
      }

      var offsetFormat = fmt == 'R' ? "Z".AsSpan() : "G".AsSpan();

      if (!_offset.TryFormat(utf8Destination[ldtWritten..], out var offWritten, offsetFormat, provider))
      {
         return false;
      }

      bytesWritten = ldtWritten + offWritten;
      return true;
   }

   /// <inheritdoc />
   public static OffsetDateTime Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static OffsetDateTime Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      var parsed = TryParseResult(s);

      if (parsed.HasValue)
      {
         return parsed.Success;
      }

      throw new FormatException(parsed.Error.Message);
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out OffsetDateTime result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out OffsetDateTime result)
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

   /// <summary>Parses an RFC 3339 / ISO-8601 timestamp with explicit UTC offset or <c>Z</c> into a <see cref="Result{TSuccess, TError}"/>.</summary>
   public static Result<OffsetDateTime, TimeError> TryParseResult(ReadOnlySpan<char> input)
   {
      var index = 0;

      if (!TryParsePrefix(input, ref index, out var value) || index != input.Length)
      {
         return new Result<OffsetDateTime, TimeError>(TimeError.InvalidFormat("Invalid ISO-8601 / RFC 3339 offset timestamp."));
      }

      return new Result<OffsetDateTime, TimeError>(value);
   }

   /// <inheritdoc />
   public static OffsetDateTime Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 OffsetDateTime format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out OffsetDateTime result)
   {
      result = default;

      if (utf8Text.Length < 17 || utf8Text.Length > 48)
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

   internal static bool TryParsePrefix(ReadOnlySpan<char> s, ref int index, out OffsetDateTime value)
   {
      value = default;
      var pos = index;

      if (!LocalDateTime.TryParsePrefix(s, ref pos, out var localDateTime))
      {
         return false;
      }

      if (!UtcOffset.TryParsePrefix(s, ref pos, out var offset))
      {
         return false;
      }

      index = pos;
      value = new OffsetDateTime(localDateTime, offset);
      return true;
   }
}
