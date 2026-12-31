using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 4-byte UTC offset in whole seconds between <c>-18:00:00</c> and <c>+18:00:00</c>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(UtcOffsetJsonConverter))]
public readonly record struct UtcOffset :
   IComparable<UtcOffset>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<UtcOffset>,
   IUtf8SpanParsable<UtcOffset>
{
   private readonly int _totalSeconds;

   /// <summary>Zero offset (<c>+00:00</c>).</summary>
   public static UtcOffset Zero => default;

   /// <summary>Minimum supported offset (<c>-18:00:00</c>).</summary>
   public static UtcOffset MinValue { get; } = new(TimeConstants.MinOffsetSeconds);

   /// <summary>Maximum supported offset (<c>+18:00:00</c>).</summary>
   public static UtcOffset MaxValue { get; } = new(TimeConstants.MaxOffsetSeconds);

   /// <summary>Initializes a <see cref="UtcOffset"/> from exact total seconds.</summary>
   public UtcOffset(int totalSeconds)
   {
      if (totalSeconds < TimeConstants.MinOffsetSeconds || totalSeconds > TimeConstants.MaxOffsetSeconds)
      {
         throw new ArgumentOutOfRangeException(nameof(totalSeconds), totalSeconds, "UTC offset must be between -18:00:00 and +18:00:00.");
      }

      _totalSeconds = totalSeconds;
   }

   /// <summary>Gets the signed offset in total seconds.</summary>
   public int TotalSeconds => _totalSeconds;

   /// <summary>Gets the signed offset in nanoseconds.</summary>
   public long TotalNanoseconds => _totalSeconds * TimeConstants.NanosecondsPerSecond;

   /// <summary>Gets the signed offset in 100-nanosecond ticks.</summary>
   public long TotalTicks => _totalSeconds * TimeConstants.TicksPerSecond;

   /// <summary>Gets the signed whole-hour component.</summary>
   public int Hours => _totalSeconds / TimeConstants.SecondsPerHour;

   /// <summary>Gets the signed minute component (-59..+59).</summary>
   public int Minutes => (_totalSeconds % TimeConstants.SecondsPerHour) / TimeConstants.SecondsPerMinute;

   /// <summary>Gets the signed second component (-59..+59).</summary>
   public int Seconds => _totalSeconds % TimeConstants.SecondsPerMinute;

   /// <summary>Creates a <see cref="UtcOffset"/> from whole hours.</summary>
   public static UtcOffset FromHours(int hours)
      => new(checked(hours * TimeConstants.SecondsPerHour));

   /// <summary>Creates a <see cref="UtcOffset"/> from signed hours and minutes (both carrying the offset sign).</summary>
   public static UtcOffset FromHoursAndMinutes(int hours, int minutes)
   {
      if ((hours < 0 && minutes > 0) || (hours > 0 && minutes < 0))
      {
         throw new ArgumentException("Hours and minutes must have consistent signs.", nameof(minutes));
      }

      if (minutes < -59 || minutes > 59)
      {
         throw new ArgumentOutOfRangeException(nameof(minutes), minutes, "Minutes must be between -59 and 59.");
      }

      return new UtcOffset(checked((hours * TimeConstants.SecondsPerHour) + (minutes * TimeConstants.SecondsPerMinute)));
   }

   /// <summary>Creates a <see cref="UtcOffset"/> from total seconds.</summary>
   public static UtcOffset FromSeconds(int totalSeconds) => new(totalSeconds);

   /// <summary>Attempts to create a <see cref="UtcOffset"/> from total seconds without throwing.</summary>
   public static Result<UtcOffset, TimeError> TryFromSeconds(int totalSeconds)
   {
      if (totalSeconds < TimeConstants.MinOffsetSeconds || totalSeconds > TimeConstants.MaxOffsetSeconds)
      {
         return new Result<UtcOffset, TimeError>(TimeError.InvalidOffset("UTC offset must be between -18:00:00 and +18:00:00."));
      }

      return new Result<UtcOffset, TimeError>(new UtcOffset(totalSeconds));
   }

   /// <summary>Creates a <see cref="UtcOffset"/> from a <see cref="TimeSpan"/>.</summary>
   public static UtcOffset FromTimeSpan(TimeSpan timeSpan)
   {
      if (timeSpan.Ticks % TimeConstants.TicksPerSecond != 0)
      {
         throw new ArgumentException("UTC offset TimeSpan must be whole seconds.", nameof(timeSpan));
      }

      var totalSeconds = timeSpan.Ticks / TimeConstants.TicksPerSecond;

      if (totalSeconds < TimeConstants.MinOffsetSeconds || totalSeconds > TimeConstants.MaxOffsetSeconds)
      {
         throw new ArgumentOutOfRangeException(nameof(timeSpan), timeSpan, "UTC offset must be between -18:00:00 and +18:00:00.");
      }

      return new UtcOffset((int)totalSeconds);
   }

   /// <summary>Converts this offset to a BCL <see cref="TimeSpan"/>.</summary>
   public TimeSpan ToTimeSpan() => TimeSpan.FromSeconds(_totalSeconds);

   /// <summary>Converts this offset to a <see cref="Duration"/>.</summary>
   public Duration ToDuration() => Duration.FromSeconds(_totalSeconds);

   /// <summary>Negates this offset.</summary>
   public static UtcOffset operator -(UtcOffset offset) => new(-offset._totalSeconds);

   /// <summary>Unary plus operator.</summary>
   public static UtcOffset operator +(UtcOffset offset) => offset;

   /// <summary>Adds two offsets if the result stays within valid bounds.</summary>
   public static UtcOffset operator +(UtcOffset left, UtcOffset right) => new(checked(left._totalSeconds + right._totalSeconds));

   /// <summary>Subtracts two offsets if the result stays within valid bounds.</summary>
   public static UtcOffset operator -(UtcOffset left, UtcOffset right) => new(checked(left._totalSeconds - right._totalSeconds));

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is strictly less than <paramref name="right"/>.</summary>
   public static bool operator <(UtcOffset left, UtcOffset right) => left._totalSeconds < right._totalSeconds;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is less than or equal to <paramref name="right"/>.</summary>
   public static bool operator <=(UtcOffset left, UtcOffset right) => left._totalSeconds <= right._totalSeconds;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is strictly greater than <paramref name="right"/>.</summary>
   public static bool operator >(UtcOffset left, UtcOffset right) => left._totalSeconds > right._totalSeconds;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is greater than or equal to <paramref name="right"/>.</summary>
   public static bool operator >=(UtcOffset left, UtcOffset right) => left._totalSeconds >= right._totalSeconds;

   /// <inheritdoc />
   public int CompareTo(UtcOffset other) => _totalSeconds.CompareTo(other._totalSeconds);

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[16];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("UTC offset formatting exceeded buffer capacity.");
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

      if (format.Length > 1 || fmt is not ('G' or 'Z' or 'L' or 'M'))
      {
         throw new FormatException($"Unsupported UtcOffset format specifier '{new string(format)}'.");
      }

      if (fmt == 'Z' && _totalSeconds == 0)
      {
         if (destination.Length < 1)
         {
            return false;
         }

         destination[0] = 'Z';
         charsWritten = 1;
         return true;
      }

      var pos = 0;
      var sign = _totalSeconds < 0 ? '-' : '+';
      var abs = Math.Abs(_totalSeconds);
      var hours = abs / TimeConstants.SecondsPerHour;
      var rem = abs - (hours * TimeConstants.SecondsPerHour);
      var minutes = rem / TimeConstants.SecondsPerMinute;
      var seconds = rem - (minutes * TimeConstants.SecondsPerMinute);

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, sign)
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, hours)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, minutes))
      {
         return false;
      }

      if (fmt == 'L' || (fmt != 'M' && seconds != 0))
      {
         if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, seconds))
         {
            return false;
         }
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

      if (format.Length > 1 || fmt is not ('G' or 'Z' or 'L' or 'M'))
      {
         throw new FormatException($"Unsupported UtcOffset format specifier '{new string(format)}'.");
      }

      if (fmt == 'Z' && _totalSeconds == 0)
      {
         if (utf8Destination.Length < 1)
         {
            return false;
         }

         utf8Destination[0] = (byte)'Z';
         bytesWritten = 1;
         return true;
      }

      var pos = 0;
      var sign = _totalSeconds < 0 ? (byte)'-' : (byte)'+';
      var abs = Math.Abs(_totalSeconds);
      var hours = abs / TimeConstants.SecondsPerHour;
      var rem = abs - (hours * TimeConstants.SecondsPerHour);
      var minutes = rem / TimeConstants.SecondsPerMinute;
      var seconds = rem - (minutes * TimeConstants.SecondsPerMinute);

      if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, sign)
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, hours)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)':')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, minutes))
      {
         return false;
      }

      if (fmt == 'L' || (fmt != 'M' && seconds != 0))
      {
         if (!TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)':')
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, seconds))
         {
            return false;
         }
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static UtcOffset Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static UtcOffset Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 UTC offset format.");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out UtcOffset result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out UtcOffset result)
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
   public static UtcOffset Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 UTC offset format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out UtcOffset result)
   {
      result = default;

      if (utf8Text.IsEmpty || utf8Text.Length > 16)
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

   internal static bool TryParsePrefix(ReadOnlySpan<char> s, ref int index, out UtcOffset offset)
   {
      offset = default;

      if (index >= s.Length)
      {
         return false;
      }

      var first = s[index];

      if (first is 'Z' or 'z')
      {
         index++;
         offset = Zero;
         return true;
      }

      if (first is not ('+' or '-'))
      {
         return false;
      }

      var negative = first == '-';
      var pos = index + 1;

      if (!TimeSpanFormatHelpers.TryParseTwoDigits(s, pos, out var hours))
      {
         return false;
      }

      pos += 2;
      var minutes = 0;
      var seconds = 0;

      if (pos < s.Length && s[pos] == ':')
      {
         pos++;

         if (!TimeSpanFormatHelpers.TryParseTwoDigits(s, pos, out minutes))
         {
            return false;
         }

         pos += 2;

         if (pos < s.Length && s[pos] == ':')
         {
            pos++;

            if (!TimeSpanFormatHelpers.TryParseTwoDigits(s, pos, out seconds))
            {
               return false;
            }

            pos += 2;
         }
      }
      else if (pos + 2 <= s.Length && (uint)(s[pos] - '0') <= 9)
      {
         if (!TimeSpanFormatHelpers.TryParseTwoDigits(s, pos, out minutes))
         {
            return false;
         }

         pos += 2;

         if (pos + 2 <= s.Length && (uint)(s[pos] - '0') <= 9)
         {
            if (!TimeSpanFormatHelpers.TryParseTwoDigits(s, pos, out seconds))
            {
               return false;
            }

            pos += 2;
         }
      }

      if (hours > 18 || minutes > 59 || seconds > 59)
      {
         return false;
      }

      var total = (hours * TimeConstants.SecondsPerHour) + (minutes * TimeConstants.SecondsPerMinute) + seconds;

      if (total > TimeConstants.MaxOffsetSeconds)
      {
         return false;
      }

      index = pos;
      offset = new UtcOffset(negative ? -total : total);
      return true;
   }
}
