using System.Globalization;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Immutable calendar-aware period representing human units (years, months, weeks, days, and clock units)
/// as distinct from fixed physical <see cref="Duration"/>.
/// </summary>
[JsonConverter(typeof(PeriodJsonConverter))]
public readonly record struct Period :
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<Period>,
   IUtf8SpanParsable<Period>
{
   /// <summary>Zero period.</summary>
   public static Period Zero => default;

   /// <summary>Gets the calendar years component.</summary>
   public int Years { get; }

   /// <summary>Gets the calendar months component.</summary>
   public int Months { get; }

   /// <summary>Gets the calendar weeks component.</summary>
   public int Weeks { get; }

   /// <summary>Gets the calendar days component.</summary>
   public int Days { get; }

   /// <summary>Gets the clock hours component.</summary>
   public long Hours { get; }

   /// <summary>Gets the clock minutes component.</summary>
   public long Minutes { get; }

   /// <summary>Gets the clock seconds component.</summary>
   public long Seconds { get; }

   /// <summary>Gets the clock milliseconds component.</summary>
   public long Milliseconds { get; }

   /// <summary>Gets the clock microseconds component.</summary>
   public long Microseconds { get; }

   /// <summary>Gets the clock nanoseconds component.</summary>
   public long Nanoseconds { get; }

   /// <summary>Initializes a new <see cref="Period"/> from explicit calendar and clock units.</summary>
   public Period(
      int years = 0,
      int months = 0,
      int weeks = 0,
      int days = 0,
      long hours = 0,
      long minutes = 0,
      long seconds = 0,
      long milliseconds = 0,
      long microseconds = 0,
      long nanoseconds = 0)
   {
      Years = years;
      Months = months;
      Weeks = weeks;
      Days = days;
      Hours = hours;
      Minutes = minutes;
      Seconds = seconds;
      Milliseconds = milliseconds;
      Microseconds = microseconds;
      Nanoseconds = nanoseconds;
   }

   /// <summary>Gets whether any date unit (years, months, weeks, days) is non-zero.</summary>
   public bool HasDateUnits => Years != 0 || Months != 0 || Weeks != 0 || Days != 0;

   /// <summary>Gets whether any clock time unit (hours through nanoseconds) is non-zero.</summary>
   public bool HasTimeUnits => Hours != 0 || Minutes != 0 || Seconds != 0 || Milliseconds != 0 || Microseconds != 0 || Nanoseconds != 0;

   /// <summary>Gets whether all components are zero.</summary>
   public bool IsZero => !HasDateUnits && !HasTimeUnits;

   /// <summary>Creates a period of whole calendar years.</summary>
   public static Period FromYears(int years) => new(years: years);

   /// <summary>Creates a period of whole calendar months.</summary>
   public static Period FromMonths(int months) => new(months: months);

   /// <summary>Creates a period of whole calendar weeks.</summary>
   public static Period FromWeeks(int weeks) => new(weeks: weeks);

   /// <summary>Creates a period of whole calendar days.</summary>
   public static Period FromDays(int days) => new(days: days);

   /// <summary>Creates a period of clock hours.</summary>
   public static Period FromHours(long hours) => new(hours: hours);

   /// <summary>Creates a period of clock minutes.</summary>
   public static Period FromMinutes(long minutes) => new(minutes: minutes);

   /// <summary>Creates a period of clock seconds.</summary>
   public static Period FromSeconds(long seconds) => new(seconds: seconds);

   /// <summary>Converts only the time components (hours through nanoseconds) into a fixed <see cref="Duration"/>.</summary>
   public Duration ToTimeDuration()
   {
      Int128 totalNanos = 0;
      totalNanos += (Int128)Hours * TimeConstants.NanosecondsPerHour;
      totalNanos += (Int128)Minutes * TimeConstants.NanosecondsPerMinute;
      totalNanos += (Int128)Seconds * TimeConstants.NanosecondsPerSecond;
      totalNanos += (Int128)Milliseconds * TimeConstants.NanosecondsPerMillisecond;
      totalNanos += (Int128)Microseconds * TimeConstants.NanosecondsPerMicrosecond;
      totalNanos += Nanoseconds;
      return Duration.FromNanoseconds(totalNanos);
   }

   /// <summary>Converts a period with no years or months into a fixed <see cref="Duration"/>.</summary>
   public Duration ToDuration()
   {
      if (Years != 0 || Months != 0)
      {
         throw new InvalidOperationException("Cannot convert a Period containing years or months into a fixed Duration.");
      }

      var totalDays = (long)Days + ((long)Weeks * TimeConstants.DaysPerWeek);
      var totalNanos = ((Int128)totalDays * TimeConstants.NanosecondsPerDay) + ToTimeDuration().TotalNanoseconds;
      return Duration.FromNanoseconds(totalNanos);
   }

   /// <summary>Computes the calendar <see cref="Period"/> between two <see cref="LocalDate"/> values using <paramref name="units"/>.</summary>
   public static Period Between(LocalDate start, LocalDate end, PeriodUnits units = PeriodUnits.YearMonthDay)
   {
      if ((units & ~PeriodUnits.AllDateUnits) != 0 || units == PeriodUnits.None)
      {
         throw new ArgumentException("Units for LocalDate.Between must be non-empty date units only.", nameof(units));
      }

      if (start == end)
      {
         return Zero;
      }

      var forward = end > start;
      var cursor = start;
      var years = 0;
      var months = 0;
      var weeks = 0;
      var days = 0;

      if ((units & PeriodUnits.Years) != 0)
      {
         years = end.Year - cursor.Year;
         var candidate = cursor.PlusYears(years);

         if ((forward && candidate > end) || (!forward && candidate < end))
         {
            years += forward ? -1 : 1;
            candidate = cursor.PlusYears(years);
         }

         cursor = candidate;
      }

      if ((units & PeriodUnits.Months) != 0)
      {
         months = ((end.Year - cursor.Year) * 12) + (end.Month - cursor.Month);
         var candidate = cursor.PlusMonths(months);

         if ((forward && candidate > end) || (!forward && candidate < end))
         {
            months += forward ? -1 : 1;
            candidate = cursor.PlusMonths(months);
         }

         cursor = candidate;
      }

      var remainingDays = end.DayNumber - cursor.DayNumber;

      if ((units & PeriodUnits.Weeks) != 0)
      {
         weeks = remainingDays / TimeConstants.DaysPerWeek;
         remainingDays %= TimeConstants.DaysPerWeek;
      }

      if ((units & PeriodUnits.Days) != 0)
      {
         days = remainingDays;
      }

      return new Period(years, months, weeks, days);
   }

   /// <summary>Computes the calendar and clock <see cref="Period"/> between two <see cref="LocalDateTime"/> values.</summary>
   public static Period Between(LocalDateTime start, LocalDateTime end, PeriodUnits units = PeriodUnits.AllUnits)
   {
      if (units == PeriodUnits.None || (units & ~PeriodUnits.AllUnits) != 0)
      {
         throw new ArgumentException("At least one valid PeriodUnit must be specified.", nameof(units));
      }

      if (start == end)
      {
         return Zero;
      }

      var forward = end > start;
      var cursor = start;
      var years = 0;
      var months = 0;
      var weeks = 0;
      var days = 0;

      if ((units & PeriodUnits.Years) != 0)
      {
         years = end.Year - cursor.Year;
         var candidate = cursor.PlusYears(years);

         if ((forward && candidate > end) || (!forward && candidate < end))
         {
            years += forward ? -1 : 1;
            candidate = cursor.PlusYears(years);
         }

         cursor = candidate;
      }

      if ((units & PeriodUnits.Months) != 0)
      {
         months = ((end.Year - cursor.Year) * 12) + (end.Month - cursor.Month);
         var candidate = cursor.PlusMonths(months);

         if ((forward && candidate > end) || (!forward && candidate < end))
         {
            months += forward ? -1 : 1;
            candidate = cursor.PlusMonths(months);
         }

         cursor = candidate;
      }

      var dayDiff = (long)end.Date.DayNumber - cursor.Date.DayNumber;
      var nanoDiff = end.TimeOfDay.NanosecondOfDay - cursor.TimeOfDay.NanosecondOfDay;

      if (forward && nanoDiff < 0)
      {
         dayDiff--;
         nanoDiff += TimeConstants.NanosecondsPerDay;
      }
      else if (!forward && nanoDiff > 0)
      {
         dayDiff++;
         nanoDiff -= TimeConstants.NanosecondsPerDay;
      }

      if ((units & PeriodUnits.Weeks) != 0)
      {
         weeks = (int)(dayDiff / TimeConstants.DaysPerWeek);
         dayDiff %= TimeConstants.DaysPerWeek;
      }

      if ((units & PeriodUnits.Days) != 0)
      {
         days = (int)dayDiff;
         dayDiff = 0;
      }

      Int128 remainingNanos = ((Int128)dayDiff * TimeConstants.NanosecondsPerDay) + nanoDiff;
      long hours = 0;
      long minutes = 0;
      long seconds = 0;
      long milliseconds = 0;
      long microseconds = 0;
      long nanoseconds = 0;

      if ((units & PeriodUnits.Hours) != 0)
      {
         hours = (long)(remainingNanos / TimeConstants.NanosecondsPerHour);
         remainingNanos %= TimeConstants.NanosecondsPerHour;
      }

      if ((units & PeriodUnits.Minutes) != 0)
      {
         minutes = (long)(remainingNanos / TimeConstants.NanosecondsPerMinute);
         remainingNanos %= TimeConstants.NanosecondsPerMinute;
      }

      if ((units & PeriodUnits.Seconds) != 0)
      {
         seconds = (long)(remainingNanos / TimeConstants.NanosecondsPerSecond);
         remainingNanos %= TimeConstants.NanosecondsPerSecond;
      }

      if ((units & PeriodUnits.Milliseconds) != 0)
      {
         milliseconds = (long)(remainingNanos / TimeConstants.NanosecondsPerMillisecond);
         remainingNanos %= TimeConstants.NanosecondsPerMillisecond;
      }

      if ((units & PeriodUnits.Microseconds) != 0)
      {
         microseconds = (long)(remainingNanos / TimeConstants.NanosecondsPerMicrosecond);
         remainingNanos %= TimeConstants.NanosecondsPerMicrosecond;
      }

      if ((units & PeriodUnits.Nanoseconds) != 0)
      {
         nanoseconds = checked((long)remainingNanos);
      }

      return new Period(years, months, weeks, days, hours, minutes, seconds, milliseconds, microseconds, nanoseconds);
   }

   /// <summary>Returns a copy with excess clock time units normalized into canonical hours, minutes, seconds, milliseconds, microseconds, and nanoseconds.</summary>
   public Period NormalizeTime()
   {
      if (!HasTimeUnits)
      {
         return this;
      }

      var total = ToTimeDuration().TotalNanoseconds;
      var hours = (long)(total / TimeConstants.NanosecondsPerHour);
      total %= TimeConstants.NanosecondsPerHour;
      var minutes = (long)(total / TimeConstants.NanosecondsPerMinute);
      total %= TimeConstants.NanosecondsPerMinute;
      var seconds = (long)(total / TimeConstants.NanosecondsPerSecond);
      total %= TimeConstants.NanosecondsPerSecond;
      var milliseconds = (long)(total / TimeConstants.NanosecondsPerMillisecond);
      total %= TimeConstants.NanosecondsPerMillisecond;
      var microseconds = (long)(total / TimeConstants.NanosecondsPerMicrosecond);
      var nanoseconds = (long)(total % TimeConstants.NanosecondsPerMicrosecond);

      return new Period(Years, Months, Weeks, Days, hours, minutes, seconds, milliseconds, microseconds, nanoseconds);
   }

   /// <summary>Creates a mutable <see cref="PeriodBuilder"/> initialized with this period's values.</summary>
   public PeriodBuilder ToBuilder() => new(this);

   /// <summary>Adds two periods component-wise using checked arithmetic.</summary>
   public static Period operator +(Period left, Period right)
      => new(
         checked(left.Years + right.Years),
         checked(left.Months + right.Months),
         checked(left.Weeks + right.Weeks),
         checked(left.Days + right.Days),
         checked(left.Hours + right.Hours),
         checked(left.Minutes + right.Minutes),
         checked(left.Seconds + right.Seconds),
         checked(left.Milliseconds + right.Milliseconds),
         checked(left.Microseconds + right.Microseconds),
         checked(left.Nanoseconds + right.Nanoseconds));

   /// <summary>Subtracts two periods component-wise using checked arithmetic.</summary>
   public static Period operator -(Period left, Period right)
      => new(
         checked(left.Years - right.Years),
         checked(left.Months - right.Months),
         checked(left.Weeks - right.Weeks),
         checked(left.Days - right.Days),
         checked(left.Hours - right.Hours),
         checked(left.Minutes - right.Minutes),
         checked(left.Seconds - right.Seconds),
         checked(left.Milliseconds - right.Milliseconds),
         checked(left.Microseconds - right.Microseconds),
         checked(left.Nanoseconds - right.Nanoseconds));

   /// <summary>Negates every component of a period using checked arithmetic.</summary>
   public static Period operator -(Period period)
      => new(
         checked(-period.Years),
         checked(-period.Months),
         checked(-period.Weeks),
         checked(-period.Days),
         checked(-period.Hours),
         checked(-period.Minutes),
         checked(-period.Seconds),
         checked(-period.Milliseconds),
         checked(-period.Microseconds),
         checked(-period.Nanoseconds));

   /// <inheritdoc />
   public override string ToString() => ToString("G", CultureInfo.InvariantCulture);

   /// <inheritdoc />
   public string ToString(string? format, IFormatProvider? formatProvider)
   {
      Span<char> buffer = stackalloc char[128];

      if (TryFormat(buffer, out var written, format.AsSpan(), formatProvider))
      {
         return new string(buffer[..written]);
      }

      throw new FormatException("Period formatting exceeded buffer capacity.");
   }

   /// <inheritdoc />
   public bool TryFormat(
      Span<char> destination,
      out int charsWritten,
      ReadOnlySpan<char> format = default,
      IFormatProvider? provider = null)
   {
      charsWritten = 0;
      var pos = 0;

      var subSecNanos = ((Int128)Milliseconds * TimeConstants.NanosecondsPerMillisecond)
         + ((Int128)Microseconds * TimeConstants.NanosecondsPerMicrosecond)
         + Nanoseconds;

      var totalSecNanos = ((Int128)Seconds * TimeConstants.NanosecondsPerSecond) + subSecNanos;
      var hasEffectiveTimeUnits = Hours != 0 || Minutes != 0 || totalSecNanos != 0;

      if (!HasDateUnits && !hasEffectiveTimeUnits)
      {
         if (!TimeSpanFormatHelpers.TryWriteChars(destination, ref pos, "P0D".AsSpan()))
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

      if (!TryAppendUnit(destination, ref pos, Years, 'Y')
          || !TryAppendUnit(destination, ref pos, Months, 'M')
          || !TryAppendUnit(destination, ref pos, Weeks, 'W')
          || !TryAppendUnit(destination, ref pos, Days, 'D'))
      {
         return false;
      }

      if (hasEffectiveTimeUnits)
      {
         if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, 'T')
             || !TryAppendUnit(destination, ref pos, Hours, 'H')
             || !TryAppendUnit(destination, ref pos, Minutes, 'M'))
         {
            return false;
         }

         if (totalSecNanos != 0)
         {
            var neg = totalSecNanos < 0;

            if (neg)
            {
               if (!TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-'))
               {
                  return false;
               }

               totalSecNanos = -totalSecNanos;
            }

            var wholeSec = totalSecNanos / TimeConstants.NanosecondsPerSecond;
            var fracNanos = (int)(totalSecNanos % TimeConstants.NanosecondsPerSecond);

            if (!wholeSec.TryFormat(destination[pos..], out var sw, provider: CultureInfo.InvariantCulture))
            {
               return false;
            }

            pos += sw;

            if (!TimeSpanFormatHelpers.TryWriteFractionalNanoseconds(destination, ref pos, fracNanos, fixedNineDigits: false)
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
      Span<char> chars = stackalloc char[128];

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
   public static Period Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static Period Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      var parsed = TryParseResult(s);

      if (parsed.HasValue)
      {
         return parsed.Success;
      }

      throw new FormatException(parsed.Error.Message);
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out Period result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Period result)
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

   /// <summary>Parses an ISO-8601 period (<c>P1Y2M3DT4H5M6.5S</c>) into a <see cref="Result{TSuccess, TError}"/>.</summary>
   public static Result<Period, TimeError> TryParseResult(ReadOnlySpan<char> input)
   {
      if (input.IsEmpty)
      {
         return new Result<Period, TimeError>(TimeError.InvalidPeriod("Period text is empty."));
      }

      var index = 0;
      var overallNegative = false;

      if (input[0] == '-')
      {
         overallNegative = true;
         index = 1;
      }
      else if (input[0] == '+')
      {
         index = 1;
      }

      if (index >= input.Length || input[index] is not ('P' or 'p'))
      {
         return new Result<Period, TimeError>(TimeError.InvalidPeriod("ISO-8601 period must start with 'P'."));
      }

      index++;

      if (index >= input.Length)
      {
         return new Result<Period, TimeError>(TimeError.InvalidPeriod("ISO-8601 period contains no units."));
      }

      var inTime = false;
      var seenAny = false;
      var lastOrder = -1;
      var years = 0;
      var months = 0;
      var weeks = 0;
      var days = 0;
      long hours = 0;
      long minutes = 0;
      long seconds = 0;
      long milliseconds = 0;
      long microseconds = 0;
      long nanoseconds = 0;

      while (index < input.Length)
      {
         if (input[index] is 'T' or 't')
         {
            if (inTime)
            {
               return new Result<Period, TimeError>(TimeError.InvalidPeriod("Duplicate 'T' designator in period."));
            }

            inTime = true;
            index++;

            if (index >= input.Length)
            {
               return new Result<Period, TimeError>(TimeError.InvalidPeriod("Trailing 'T' with no time units in period."));
            }

            continue;
         }

         var compNeg = false;

         if (input[index] == '-')
         {
            compNeg = true;
            index++;
         }
         else if (input[index] == '+')
         {
            index++;
         }

         var numStart = index;

         while (index < input.Length && (uint)(input[index] - '0') <= 9)
         {
            index++;
         }

         if (index == numStart || index >= input.Length)
         {
            return new Result<Period, TimeError>(TimeError.InvalidPeriod("Malformed numeric value in period."));
         }

         if (!long.TryParse(input[numStart..index], NumberStyles.None, CultureInfo.InvariantCulture, out var whole))
         {
            return new Result<Period, TimeError>(TimeError.Overflow("Period numeric value overflowed Int64."));
         }

         var fracNanos = 0;
         var hasFraction = false;

         if (input[index] is '.' or ',')
         {
            hasFraction = true;

            if (!TimeSpanFormatHelpers.TryParseFractionalNanoseconds(input, ref index, out fracNanos) || index >= input.Length)
            {
               return new Result<Period, TimeError>(TimeError.InvalidPeriod("Malformed fractional seconds in period."));
            }
         }

         var unit = char.ToUpperInvariant(input[index++]);
         var effectiveNeg = overallNegative ^ compNeg;
         var signedWhole = effectiveNeg ? -whole : whole;
         int order;

         if (!inTime)
         {
            if (hasFraction)
            {
               return new Result<Period, TimeError>(TimeError.InvalidPeriod("Fractional date units are not supported in ISO-8601 Period."));
            }

            if (signedWhole < int.MinValue || signedWhole > int.MaxValue)
            {
               return new Result<Period, TimeError>(TimeError.Overflow("Period date component overflowed Int32."));
            }

            switch (unit)
            {
               case 'Y':
                  order = 0;
                  years = (int)signedWhole;
                  break;
               case 'M':
                  order = 1;
                  months = (int)signedWhole;
                  break;
               case 'W':
                  order = 2;
                  weeks = (int)signedWhole;
                  break;
               case 'D':
                  order = 3;
                  days = (int)signedWhole;
                  break;
               default:
                  return new Result<Period, TimeError>(TimeError.InvalidPeriod($"Unknown date unit '{unit}' in period."));
            }
         }
         else
         {
            switch (unit)
            {
               case 'H':
                  if (hasFraction)
                  {
                     return new Result<Period, TimeError>(TimeError.InvalidPeriod("Fractional hours are not supported in Period."));
                  }

                  order = 4;
                  hours = signedWhole;
                  break;
               case 'M':
                  if (hasFraction)
                  {
                     return new Result<Period, TimeError>(TimeError.InvalidPeriod("Fractional minutes are not supported in Period."));
                  }

                  order = 5;
                  minutes = signedWhole;
                  break;
               case 'S':
                  order = 6;
                  seconds = signedWhole;

                  if (fracNanos != 0)
                  {
                     var signedNanos = effectiveNeg ? -fracNanos : fracNanos;
                     milliseconds = signedNanos / TimeConstants.NanosecondsPerMillisecond;
                     var remUs = signedNanos % TimeConstants.NanosecondsPerMillisecond;
                     microseconds = remUs / TimeConstants.NanosecondsPerMicrosecond;
                     nanoseconds = remUs % TimeConstants.NanosecondsPerMicrosecond;
                  }

                  break;
               default:
                  return new Result<Period, TimeError>(TimeError.InvalidPeriod($"Unknown time unit '{unit}' in period."));
            }
         }

         if (order <= lastOrder)
         {
            return new Result<Period, TimeError>(TimeError.InvalidPeriod("Period components must be ordered Y-M-W-D-H-M-S without duplicates."));
         }

         lastOrder = order;
         seenAny = true;
      }

      if (!seenAny)
      {
         return new Result<Period, TimeError>(TimeError.InvalidPeriod("Period contained no components."));
      }

      return new Result<Period, TimeError>(new Period(years, months, weeks, days, hours, minutes, seconds, milliseconds, microseconds, nanoseconds));
   }

   /// <inheritdoc />
   public static Period Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 Period format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Period result)
   {
      result = default;

      if (utf8Text.IsEmpty || utf8Text.Length > 128)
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

   private static bool TryAppendUnit(Span<char> destination, ref int pos, long value, char designator)
   {
      if (value == 0)
      {
         return true;
      }

      if (!value.TryFormat(destination[pos..], out var written, provider: CultureInfo.InvariantCulture))
      {
         return false;
      }

      pos += written;
      return TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, designator);
   }
}
