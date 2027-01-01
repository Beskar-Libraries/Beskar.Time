using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 16-byte fixed elapsed physical time span with exact nanosecond precision across more than +/-5.8 million years.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(DurationJsonConverter))]
public readonly record struct Duration :
   IComparable<Duration>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<Duration>,
   IUtf8SpanParsable<Duration>
{
   private readonly long _nanoOfDay;
   private readonly int _days;

   /// <summary>Zero elapsed duration.</summary>
   public static Duration Zero => default;

   /// <summary>Smallest representable non-zero positive duration (1 nanosecond).</summary>
   public static Duration Epsilon { get; } = new(0, 1L);

   /// <summary>Minimum representable duration.</summary>
   public static Duration MinValue { get; } = new(int.MinValue, 0L);

   /// <summary>Maximum representable duration.</summary>
   public static Duration MaxValue { get; } = new(int.MaxValue, TimeConstants.NanosecondsPerDay - 1L);

   internal Duration(int floorDays, long nanoOfFloorDay)
   {
      _days = floorDays;
      _nanoOfDay = nanoOfFloorDay;
   }

   /// <summary>Gets the floor-divided whole days component used internally for branchless arithmetic.</summary>
   public int FloorDays => _days;

   /// <summary>Gets the non-negative nanosecond offset within the floor day (0..86,399,999,999,999).</summary>
   public long NanoOfFloorDay => _nanoOfDay;

   /// <summary>Gets the exact total duration in nanoseconds as an <see cref="Int128"/>.</summary>
   public Int128 TotalNanoseconds => ((Int128)_days * TimeConstants.NanosecondsPerDay) + _nanoOfDay;

   /// <summary>Gets the truncated total 100-nanosecond ticks.</summary>
   public long TotalTicks => checked((long)(TotalNanoseconds / TimeConstants.NanosecondsPerTick));

   /// <summary>Gets the truncated total microseconds.</summary>
   public long TotalMicroseconds => checked((long)(TotalNanoseconds / TimeConstants.NanosecondsPerMicrosecond));

   /// <summary>Gets the total milliseconds as a double-precision floating-point value.</summary>
   public double TotalMilliseconds => (double)TotalNanoseconds / TimeConstants.NanosecondsPerMillisecond;

   /// <summary>Gets the total seconds as a double-precision floating-point value.</summary>
   public double TotalSeconds => (double)TotalNanoseconds / TimeConstants.NanosecondsPerSecond;

   /// <summary>Gets the total minutes as a double-precision floating-point value.</summary>
   public double TotalMinutes => (double)TotalNanoseconds / TimeConstants.NanosecondsPerMinute;

   /// <summary>Gets the total hours as a double-precision floating-point value.</summary>
   public double TotalHours => (double)TotalNanoseconds / TimeConstants.NanosecondsPerHour;

   /// <summary>Gets the total days as a double-precision floating-point value.</summary>
   public double TotalDays => (double)TotalNanoseconds / TimeConstants.NanosecondsPerDay;

   /// <summary>Gets the signed whole-days component truncated toward zero.</summary>
   public int Days => (int)(TotalNanoseconds / TimeConstants.NanosecondsPerDay);

   /// <summary>Gets the signed hours component (-23..23) truncated toward zero.</summary>
   public int Hours => (int)((TotalNanoseconds % TimeConstants.NanosecondsPerDay) / TimeConstants.NanosecondsPerHour);

   /// <summary>Gets the signed minutes component (-59..59) truncated toward zero.</summary>
   public int Minutes => (int)((TotalNanoseconds % TimeConstants.NanosecondsPerHour) / TimeConstants.NanosecondsPerMinute);

   /// <summary>Gets the signed seconds component (-59..59) truncated toward zero.</summary>
   public int Seconds => (int)((TotalNanoseconds % TimeConstants.NanosecondsPerMinute) / TimeConstants.NanosecondsPerSecond);

   /// <summary>Gets the signed sub-second nanoseconds component (-999,999,999..999,999,999).</summary>
   public int SubsecondNanoseconds => (int)(TotalNanoseconds % TimeConstants.NanosecondsPerSecond);

   /// <summary>Gets whether this duration is zero.</summary>
   public bool IsZero => _days == 0 && _nanoOfDay == 0;

   /// <summary>Gets whether this duration is strictly positive.</summary>
   public bool IsPositive => _days > 0 || (_days == 0 && _nanoOfDay > 0);

   /// <summary>Gets whether this duration is strictly negative.</summary>
   public bool IsNegative => _days < 0;

   /// <summary>Creates a <see cref="Duration"/> from exact total nanoseconds.</summary>
   public static Duration FromNanoseconds(Int128 nanoseconds)
   {
      var result = TryFromNanoseconds(nanoseconds);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Attempts to create a <see cref="Duration"/> from total nanoseconds without throwing.</summary>
   public static Result<Duration, TimeError> TryFromNanoseconds(Int128 nanoseconds)
   {
      var days = IsoCalendarMath.FloorDivRem(nanoseconds, TimeConstants.NanosecondsPerDay, out var rem);

      if (days < int.MinValue || days > int.MaxValue)
      {
         return new Result<Duration, TimeError>(TimeError.Overflow("Duration exceeded supported day bounds."));
      }

      return new Result<Duration, TimeError>(new Duration((int)days, rem));
   }

   /// <summary>Creates a <see cref="Duration"/> from 64-bit nanoseconds.</summary>
   public static Duration FromNanoseconds(long nanoseconds)
   {
      var days = IsoCalendarMath.FloorDivRem(nanoseconds, TimeConstants.NanosecondsPerDay, out var rem);
      return new Duration((int)days, rem);
   }

   /// <summary>Creates a <see cref="Duration"/> from 100-nanosecond ticks.</summary>
   public static Duration FromTicks(long ticks)
   {
      var days = IsoCalendarMath.FloorDivRem(ticks, TimeConstants.TicksPerDay, out var remTicks);
      return new Duration((int)days, remTicks * TimeConstants.NanosecondsPerTick);
   }

   /// <summary>Creates a <see cref="Duration"/> from microseconds.</summary>
   public static Duration FromMicroseconds(long microseconds)
   {
      var days = IsoCalendarMath.FloorDivRem(microseconds, TimeConstants.MicrosecondsPerDay, out var remUs);
      return new Duration((int)days, remUs * TimeConstants.NanosecondsPerMicrosecond);
   }

   /// <summary>Creates a <see cref="Duration"/> from milliseconds.</summary>
   public static Duration FromMilliseconds(long milliseconds)
   {
      var days = IsoCalendarMath.FloorDivRem(milliseconds, TimeConstants.MillisecondsPerDay, out var remMs);

      if (days < int.MinValue || days > int.MaxValue)
      {
         throw new OverflowException("Duration milliseconds overflowed supported day bounds.");
      }

      return new Duration((int)days, remMs * TimeConstants.NanosecondsPerMillisecond);
   }

   /// <summary>Creates a <see cref="Duration"/> from seconds.</summary>
   public static Duration FromSeconds(long seconds)
   {
      var days = IsoCalendarMath.FloorDivRem(seconds, TimeConstants.SecondsPerDay, out var remSec);

      if (days < int.MinValue || days > int.MaxValue)
      {
         throw new OverflowException("Duration seconds overflowed supported day bounds.");
      }

      return new Duration((int)days, remSec * TimeConstants.NanosecondsPerSecond);
   }

   /// <summary>Creates a <see cref="Duration"/> from minutes.</summary>
   public static Duration FromMinutes(long minutes)
   {
      var days = IsoCalendarMath.FloorDivRem(minutes, TimeConstants.MinutesPerDay, out var remMin);

      if (days < int.MinValue || days > int.MaxValue)
      {
         throw new OverflowException("Duration minutes overflowed supported day bounds.");
      }

      return new Duration((int)days, remMin * TimeConstants.NanosecondsPerMinute);
   }

   /// <summary>Creates a <see cref="Duration"/> from hours.</summary>
   public static Duration FromHours(long hours)
   {
      var days = IsoCalendarMath.FloorDivRem(hours, TimeConstants.HoursPerDay, out var remHours);

      if (days < int.MinValue || days > int.MaxValue)
      {
         throw new OverflowException("Duration hours overflowed supported day bounds.");
      }

      return new Duration((int)days, remHours * TimeConstants.NanosecondsPerHour);
   }

   /// <summary>Creates a <see cref="Duration"/> from whole standard 24-hour days.</summary>
   public static Duration FromDays(int days) => new(days, 0L);

   /// <summary>Creates a <see cref="Duration"/> from whole 7-day weeks.</summary>
   public static Duration FromWeeks(int weeks) => new(checked(weeks * TimeConstants.DaysPerWeek), 0L);

   /// <summary>Creates a <see cref="Duration"/> from a BCL <see cref="TimeSpan"/>.</summary>
   public static Duration FromTimeSpan(TimeSpan timeSpan) => FromTicks(timeSpan.Ticks);

   /// <summary>Converts this duration to a BCL <see cref="TimeSpan"/> (truncating sub-100ns precision).</summary>
   public TimeSpan ToTimeSpan()
   {
      var ticks = TotalNanoseconds / TimeConstants.NanosecondsPerTick;

      if (ticks < long.MinValue || ticks > long.MaxValue)
      {
         throw new OverflowException("Duration exceeded TimeSpan bounds.");
      }

      return TimeSpan.FromTicks((long)ticks);
   }

   /// <summary>Attempts to add <paramref name="other"/> without throwing.</summary>
   public Result<Duration, TimeError> TryAdd(Duration other)
   {
      var nano = _nanoOfDay + other._nanoOfDay;
      var carry = 0L;

      if (nano >= TimeConstants.NanosecondsPerDay)
      {
         nano -= TimeConstants.NanosecondsPerDay;
         carry = 1L;
      }

      var days = (long)_days + other._days + carry;

      if (days < int.MinValue || days > int.MaxValue)
      {
         return new Result<Duration, TimeError>(TimeError.Overflow("Duration addition overflowed supported day bounds."));
      }

      return new Result<Duration, TimeError>(new Duration((int)days, nano));
   }

   /// <summary>Attempts to subtract <paramref name="other"/> without throwing.</summary>
   public Result<Duration, TimeError> TrySubtract(Duration other)
   {
      var nano = _nanoOfDay - other._nanoOfDay;
      var borrow = 0L;

      if (nano < 0)
      {
         nano += TimeConstants.NanosecondsPerDay;
         borrow = 1L;
      }

      var days = (long)_days - other._days - borrow;

      if (days < int.MinValue || days > int.MaxValue)
      {
         return new Result<Duration, TimeError>(TimeError.Overflow("Duration subtraction overflowed supported day bounds."));
      }

      return new Result<Duration, TimeError>(new Duration((int)days, nano));
   }

   /// <summary>Attempts to negate this duration without throwing.</summary>
   public Result<Duration, TimeError> TryNegate()
   {
      if (_nanoOfDay == 0)
      {
         if (_days == int.MinValue)
         {
            return new Result<Duration, TimeError>(TimeError.Overflow("Cannot negate Duration.MinValue."));
         }

         return new Result<Duration, TimeError>(new Duration(-_days, 0L));
      }

      var negDays = -(long)_days - 1L;

      if (negDays < int.MinValue || negDays > int.MaxValue)
      {
         return new Result<Duration, TimeError>(TimeError.Overflow("Duration negation overflowed supported day bounds."));
      }

      return new Result<Duration, TimeError>(new Duration((int)negDays, TimeConstants.NanosecondsPerDay - _nanoOfDay));
   }

   /// <summary>Attempts to compute the absolute value without throwing.</summary>
   public Result<Duration, TimeError> TryAbs()
      => IsNegative ? TryNegate() : new Result<Duration, TimeError>(this);

   /// <summary>Returns the absolute duration.</summary>
   public Duration Abs()
   {
      var abs = TryAbs();

      if (abs.HasValue)
      {
         return abs.Success;
      }

      throw new OverflowException(abs.Error.Message);
   }

   /// <summary>Attempts to multiply this duration by an integer scalar without throwing.</summary>
   public Result<Duration, TimeError> TryMultiply(long factor)
   {
      try
      {
         var total = checked(TotalNanoseconds * factor);
         return TryFromNanoseconds(total);
      }
      catch (OverflowException)
      {
         return new Result<Duration, TimeError>(TimeError.Overflow("Duration multiplication overflowed Int128 nanoseconds."));
      }
   }

   /// <summary>Attempts to divide this duration by a non-zero integer divisor without throwing.</summary>
   public Result<Duration, TimeError> TryDivide(long divisor)
   {
      if (divisor == 0)
      {
         return new Result<Duration, TimeError>(TimeError.DivisionByZero("Cannot divide Duration by zero."));
      }

      var quotient = TotalNanoseconds / divisor;
      return TryFromNanoseconds(quotient);
   }

   /// <summary>Returns the shorter of two durations.</summary>
   public static Duration Min(Duration left, Duration right) => left <= right ? left : right;

   /// <summary>Returns the longer of two durations.</summary>
   public static Duration Max(Duration left, Duration right) => left >= right ? left : right;

   /// <summary>Adds two durations using checked arithmetic.</summary>
   public static Duration operator +(Duration left, Duration right)
   {
      var result = left.TryAdd(right);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Subtracts two durations using checked arithmetic.</summary>
   public static Duration operator -(Duration left, Duration right)
   {
      var result = left.TrySubtract(right);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Negates a duration using checked arithmetic.</summary>
   public static Duration operator -(Duration value)
   {
      var result = value.TryNegate();

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Unary plus operator.</summary>
   public static Duration operator +(Duration value) => value;

   /// <summary>Multiplies a duration by a 64-bit scalar.</summary>
   public static Duration operator *(Duration value, long factor)
   {
      var result = value.TryMultiply(factor);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Multiplies a duration by a 64-bit scalar.</summary>
   public static Duration operator *(long factor, Duration value) => value * factor;

   /// <summary>Divides a duration by a non-zero 64-bit divisor.</summary>
   public static Duration operator /(Duration value, long divisor)
   {
      var result = value.TryDivide(divisor);

      if (result.HasValue)
      {
         return result.Success;
      }

      if (result.Error.Code == TimeErrorCode.DivisionByZero)
      {
         throw new DivideByZeroException(result.Error.Message);
      }

      throw new OverflowException(result.Error.Message);
   }

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is strictly shorter than <paramref name="right"/>.</summary>
   public static bool operator <(Duration left, Duration right) => left.CompareTo(right) < 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is less than or equal to <paramref name="right"/>.</summary>
   public static bool operator <=(Duration left, Duration right) => left.CompareTo(right) <= 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is strictly longer than <paramref name="right"/>.</summary>
   public static bool operator >(Duration left, Duration right) => left.CompareTo(right) > 0;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is greater than or equal to <paramref name="right"/>.</summary>
   public static bool operator >=(Duration left, Duration right) => left.CompareTo(right) >= 0;

   /// <inheritdoc />
   public int CompareTo(Duration other)
   {
      var dayCmp = _days.CompareTo(other._days);
      return dayCmp != 0 ? dayCmp : _nanoOfDay.CompareTo(other._nanoOfDay);
   }

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[64];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("Duration formatting exceeded buffer capacity.");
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

      if (format.Length > 1 || fmt is not ('G' or 'I' or 'R'))
      {
         throw new FormatException($"Unsupported Duration format specifier '{new string(format)}'.");
      }

      var pos = 0;
      var total = TotalNanoseconds;
      var negative = total < 0;

      if (negative)
      {
         if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-'))
         {
            return false;
         }

         total = -total;
      }

      if (fmt == 'R')
      {
         var days = (long)(total / TimeConstants.NanosecondsPerDay);
         var rem = (long)(total % TimeConstants.NanosecondsPerDay);
         var hours = (int)(rem / TimeConstants.NanosecondsPerHour);
         rem -= hours * TimeConstants.NanosecondsPerHour;
         var minutes = (int)(rem / TimeConstants.NanosecondsPerMinute);
         rem -= minutes * TimeConstants.NanosecondsPerMinute;
         var seconds = (int)(rem / TimeConstants.NanosecondsPerSecond);
         var nanos = (int)(rem - (seconds * TimeConstants.NanosecondsPerSecond));

         if (days > 0)
         {
            if (!days.TryFormat(destination[pos..], out var dw, provider: CultureInfo.InvariantCulture))
            {
               return false;
            }

            pos += dw;

            if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '.'))
            {
               return false;
            }
         }

         if (!TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, hours)
             || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, minutes)
             || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, ':')
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, seconds)
             || !TimeSpanFormatHelpers.TryWriteFractionalNanoseconds(destination, ref pos, nanos, fixedNineDigits: false))
         {
            return false;
         }

         charsWritten = pos;
         return true;
      }

      if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'P'))
      {
         return false;
      }

      if (total == 0)
      {
         if (!TimeSpanFormatHelpers.TryWriteChars(destination, ref pos, "T0S".AsSpan()))
         {
            return false;
         }

         charsWritten = pos;
         return true;
      }

      var isoDays = (long)(total / TimeConstants.NanosecondsPerDay);
      var isoRem = (long)(total % TimeConstants.NanosecondsPerDay);

      if (isoDays > 0)
      {
         if (!isoDays.TryFormat(destination[pos..], out var dw, provider: CultureInfo.InvariantCulture))
         {
            return false;
         }

         pos += dw;

         if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'D'))
         {
            return false;
         }
      }

      if (isoRem > 0)
      {
         if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'T'))
         {
            return false;
         }

         var hours = (int)(isoRem / TimeConstants.NanosecondsPerHour);
         isoRem -= hours * TimeConstants.NanosecondsPerHour;
         var minutes = (int)(isoRem / TimeConstants.NanosecondsPerMinute);
         isoRem -= minutes * TimeConstants.NanosecondsPerMinute;
         var seconds = (int)(isoRem / TimeConstants.NanosecondsPerSecond);
         var nanos = (int)(isoRem - (seconds * TimeConstants.NanosecondsPerSecond));

         if (hours > 0)
         {
            if (!hours.TryFormat(destination[pos..], out var hw, provider: CultureInfo.InvariantCulture))
            {
               return false;
            }

            pos += hw;

            if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'H'))
            {
               return false;
            }
         }

         if (minutes > 0)
         {
            if (!minutes.TryFormat(destination[pos..], out var mw, provider: CultureInfo.InvariantCulture))
            {
               return false;
            }

            pos += mw;

            if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'M'))
            {
               return false;
            }
         }

         if (seconds > 0 || nanos > 0)
         {
            if (!seconds.TryFormat(destination[pos..], out var sw, provider: CultureInfo.InvariantCulture))
            {
               return false;
            }

            pos += sw;

            if (!TimeSpanFormatHelpers.TryWriteFractionalNanoseconds(destination, ref pos, nanos, fixedNineDigits: false)
                || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'S'))
            {
               return false;
            }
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
      Span<char> chars = stackalloc char[64];

      if (!TryFormat(chars, out var charCount, format, provider))
      {
         bytesWritten = 0;
         return false;
      }

      var pos = 0;

      if (!TimeSpanFormatHelpers.TryWriteAscii(utf8Destination, ref pos, chars[..charCount]))
      {
         bytesWritten = 0;
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static Duration Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static Duration Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      var parsed = TryParseResult(s);

      if (parsed.HasValue)
      {
         return parsed.Success;
      }

      throw new FormatException(parsed.Error.Message);
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out Duration result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Duration result)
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

   /// <summary>Parses an ISO-8601 duration (<c>P2DT3H15M0.5S</c>, <c>-PT30S</c>) into a <see cref="Result{TSuccess, TError}"/>.</summary>
   public static Result<Duration, TimeError> TryParseResult(ReadOnlySpan<char> input)
   {
      if (input.IsEmpty)
      {
         return new Result<Duration, TimeError>(TimeError.InvalidFormat("Duration text is empty."));
      }

      var index = 0;
      var negative = false;

      if (input[0] == '-')
      {
         negative = true;
         index = 1;
      }
      else if (input[0] == '+')
      {
         index = 1;
      }

      if (index >= input.Length || input[index] is not ('P' or 'p'))
      {
         return new Result<Duration, TimeError>(TimeError.InvalidFormat("ISO-8601 duration must start with 'P'."));
      }

      index++;

      if (index >= input.Length)
      {
         return new Result<Duration, TimeError>(TimeError.InvalidFormat("ISO-8601 duration has no components."));
      }

      var inTime = false;
      var seenAny = false;
      var lastOrder = -1;
      Int128 totalNanoseconds = 0;

      while (index < input.Length)
      {
         if (input[index] is 'T' or 't')
         {
            if (inTime)
            {
               return new Result<Duration, TimeError>(TimeError.InvalidFormat("Duplicate 'T' designator in duration."));
            }

            inTime = true;
            index++;

            if (index >= input.Length)
            {
               return new Result<Duration, TimeError>(TimeError.InvalidFormat("Trailing 'T' with no time components in duration."));
            }

            continue;
         }

         var numStart = index;

         while (index < input.Length && (uint)(input[index] - '0') <= 9)
         {
            index++;
         }

         if (index == numStart || index >= input.Length)
         {
            return new Result<Duration, TimeError>(TimeError.InvalidFormat("Malformed numeric component in duration."));
         }

         if (!long.TryParse(input[numStart..index], NumberStyles.None, CultureInfo.InvariantCulture, out var whole))
         {
            return new Result<Duration, TimeError>(TimeError.Overflow("Duration numeric component overflowed Int64."));
         }

         var fracNanos = 0;
         var hasFraction = false;

         if (input[index] is '.' or ',')
         {
            hasFraction = true;

            if (!TimeSpanFormatHelpers.TryParseFractionalNanoseconds(input, ref index, out fracNanos) || index >= input.Length)
            {
               return new Result<Duration, TimeError>(TimeError.InvalidFormat("Malformed fractional seconds in duration."));
            }
         }

         var unit = char.ToUpperInvariant(input[index++]);
         int order;
         Int128 componentNanos;

         if (!inTime)
         {
            if (hasFraction)
            {
               return new Result<Duration, TimeError>(TimeError.InvalidFormat("Fractional values are only supported on seconds in ISO-8601 Duration."));
            }

            switch (unit)
            {
               case 'W':
                  order = 0;
                  componentNanos = (Int128)whole * TimeConstants.DaysPerWeek * TimeConstants.NanosecondsPerDay;
                  break;
               case 'D':
                  order = 1;
                  componentNanos = (Int128)whole * TimeConstants.NanosecondsPerDay;
                  break;
               default:
                  return new Result<Duration, TimeError>(TimeError.InvalidFormat($"Unsupported date unit '{unit}' in exact Duration (use Period for years/months)."));
            }
         }
         else
         {
            switch (unit)
            {
               case 'H':
                  if (hasFraction)
                  {
                     return new Result<Duration, TimeError>(TimeError.InvalidFormat("Fractional hours are not supported in Duration."));
                  }

                  order = 2;
                  componentNanos = (Int128)whole * TimeConstants.NanosecondsPerHour;
                  break;
               case 'M':
                  if (hasFraction)
                  {
                     return new Result<Duration, TimeError>(TimeError.InvalidFormat("Fractional minutes are not supported in Duration."));
                  }

                  order = 3;
                  componentNanos = (Int128)whole * TimeConstants.NanosecondsPerMinute;
                  break;
               case 'S':
                  order = 4;
                  componentNanos = ((Int128)whole * TimeConstants.NanosecondsPerSecond) + fracNanos;
                  break;
               default:
                  return new Result<Duration, TimeError>(TimeError.InvalidFormat($"Unsupported time unit '{unit}' in Duration."));
            }
         }

         if (order <= lastOrder)
         {
            return new Result<Duration, TimeError>(TimeError.InvalidFormat("Duration components must appear in canonical descending unit order without duplicates."));
         }

         lastOrder = order;
         seenAny = true;

         try
         {
            totalNanoseconds = checked(totalNanoseconds + componentNanos);
         }
         catch (OverflowException)
         {
            return new Result<Duration, TimeError>(TimeError.Overflow("Duration total overflowed Int128."));
         }
      }

      if (!seenAny)
      {
         return new Result<Duration, TimeError>(TimeError.InvalidFormat("Duration contained no components."));
      }

      if (negative)
      {
         totalNanoseconds = -totalNanoseconds;
      }

      return TryFromNanoseconds(totalNanoseconds);
   }

   /// <inheritdoc />
   public static Duration Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 Duration format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Duration result)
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
}
