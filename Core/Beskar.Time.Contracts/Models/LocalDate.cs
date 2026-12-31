using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Serialization;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Blittable 4-byte proleptic Gregorian calendar date without time-of-day or time zone (<c>0001-01-01</c> through <c>9999-12-31</c>).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(LocalDateJsonConverter))]
public readonly record struct LocalDate :
   IComparable<LocalDate>,
   ISpanFormattable,
   IUtf8SpanFormattable,
   ISpanParsable<LocalDate>,
   IUtf8SpanParsable<LocalDate>
{
   private readonly int _dayNumber;

   /// <summary>Minimum supported date (<c>0001-01-01</c>, equal to <see langword="default"/>).</summary>
   public static LocalDate MinValue => default;

   /// <summary>Maximum supported date (<c>9999-12-31</c>).</summary>
   public static LocalDate MaxValue { get; } = new(TimeConstants.MaxDayNumber);

   /// <summary>Unix epoch date (<c>1970-01-01</c>).</summary>
   public static LocalDate UnixEpoch { get; } = new(TimeConstants.UnixEpochDayNumber);

   /// <summary>Initializes a <see cref="LocalDate"/> from validated year, month, and day components.</summary>
   public LocalDate(int year, int month, int day)
   {
      if (!IsoCalendarMath.IsValidDate(year, month, day))
      {
         throw new ArgumentOutOfRangeException(nameof(day), string.Create(CultureInfo.InvariantCulture, $"Invalid ISO calendar date {year:D4}-{month:D2}-{day:D2}."));
      }

      _dayNumber = IsoCalendarMath.DaysFromCivil(year, month, day);
   }

   /// <summary>Initializes a <see cref="LocalDate"/> from year, <see cref="IsoMonth"/>, and day.</summary>
   public LocalDate(int year, IsoMonth month, int day)
      : this(year, (int)month, day)
   {
   }

   internal LocalDate(int dayNumber)
   {
      _dayNumber = dayNumber;
   }

   /// <summary>Gets the zero-based day number since <c>0001-01-01</c> (matching <see cref="DateOnly.DayNumber"/>).</summary>
   public int DayNumber => _dayNumber;

   /// <summary>Gets the proleptic Gregorian year (1..9999).</summary>
   public int Year
   {
      get
      {
         IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out _, out _);
         return year;
      }
   }

   /// <summary>Gets the month of year (1..12).</summary>
   public int Month
   {
      get
      {
         IsoCalendarMath.CivilFromDays(_dayNumber, out _, out var month, out _);
         return month;
      }
   }

   /// <summary>Gets the strongly-typed <see cref="IsoMonth"/>.</summary>
   public IsoMonth IsoMonth => (IsoMonth)Month;

   /// <summary>Gets the day of month (1..31).</summary>
   public int Day
   {
      get
      {
         IsoCalendarMath.CivilFromDays(_dayNumber, out _, out _, out var day);
         return day;
      }
   }

   /// <summary>Gets the 1-based day of year (1..366).</summary>
   public int DayOfYear
   {
      get
      {
         IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out var day);
         return IsoCalendarMath.GetDayOfYear(year, month, day);
      }
   }

   /// <summary>Gets the ISO-8601 day of week (Monday = 1 .. Sunday = 7).</summary>
   public IsoDayOfWeek DayOfWeek => IsoCalendarMath.GetDayOfWeek(_dayNumber);

   /// <summary>Gets the calendar quarter (1..4).</summary>
   public int Quarter => ((Month - 1) / 3) + 1;

   /// <summary>Gets the ISO-8601 week-numbering year.</summary>
   public int IsoWeekYear
   {
      get
      {
         IsoCalendarMath.GetIsoWeek(_dayNumber, out var weekYear, out _);
         return weekYear;
      }
   }

   /// <summary>Gets the ISO-8601 week of year (1..53).</summary>
   public int IsoWeekOfYear
   {
      get
      {
         IsoCalendarMath.GetIsoWeek(_dayNumber, out _, out var weekOfYear);
         return weekOfYear;
      }
   }

   /// <summary>Converts this date to its containing <see cref="YearMonth"/>.</summary>
   public YearMonth ToYearMonth()
   {
      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out _);
      return new YearMonth(year, month);
   }

   /// <summary>Converts this date to its recurring <see cref="AnnualDate"/> (month and day).</summary>
   public AnnualDate ToAnnualDate()
   {
      IsoCalendarMath.CivilFromDays(_dayNumber, out _, out var month, out var day);
      return new AnnualDate(month, day);
   }

   /// <summary>Deconstructs this date into year, month, and day in a single O(1) calculation.</summary>
   public void Deconstruct(out int year, out int month, out int day)
      => IsoCalendarMath.CivilFromDays(_dayNumber, out year, out month, out day);

   /// <summary>Creates a <see cref="LocalDate"/> from a zero-based day number since <c>0001-01-01</c>.</summary>
   public static LocalDate FromDayNumber(int dayNumber)
   {
      if (dayNumber < TimeConstants.MinDayNumber || dayNumber > TimeConstants.MaxDayNumber)
      {
         throw new ArgumentOutOfRangeException(nameof(dayNumber), dayNumber, "Day number must be between 0 and 3,652,058.");
      }

      return new LocalDate(dayNumber);
   }

   /// <summary>Attempts to construct a <see cref="LocalDate"/> without throwing.</summary>
   public static Result<LocalDate, TimeError> TryCreate(int year, int month, int day)
   {
      if (!IsoCalendarMath.IsValidDate(year, month, day))
      {
         return new Result<LocalDate, TimeError>(TimeError.InvalidDate(string.Create(CultureInfo.InvariantCulture, $"Date {year}-{month}-{day} is not a valid ISO-8601 calendar date.")));
      }

      return new Result<LocalDate, TimeError>(new LocalDate(IsoCalendarMath.DaysFromCivil(year, month, day)));
   }

   /// <summary>Creates a <see cref="LocalDate"/> from an ISO-8601 week year, week number (1..53), and day of week.</summary>
   public static LocalDate FromIsoWeek(int isoWeekYear, int isoWeek, IsoDayOfWeek dayOfWeek)
   {
      if (IsoCalendarMath.TryGetDayNumberFromIsoWeek(isoWeekYear, isoWeek, dayOfWeek, out var dayNumber))
      {
         return new LocalDate(dayNumber);
      }

      throw new ArgumentOutOfRangeException(nameof(isoWeek), string.Create(CultureInfo.InvariantCulture, $"Invalid ISO week date {isoWeekYear:D4}-W{isoWeek:D2}-{(int)dayOfWeek}."));
   }

   /// <summary>Creates a <see cref="LocalDate"/> from a year and 1-based day of year (1..366).</summary>
   public static LocalDate FromYearAndDayOfYear(int year, int dayOfYear)
   {
      if (year < TimeConstants.MinYear || year > TimeConstants.MaxYear)
      {
         throw new ArgumentOutOfRangeException(nameof(year));
      }

      var maxDay = IsoCalendarMath.DaysInYear(year);

      if (dayOfYear < 1 || dayOfYear > maxDay)
      {
         throw new ArgumentOutOfRangeException(nameof(dayOfYear), dayOfYear, $"Day of year must be between 1 and {maxDay.ToString(CultureInfo.InvariantCulture)}.");
      }

      return new LocalDate(IsoCalendarMath.DaysFromCivil(year, 1, 1) + dayOfYear - 1);
   }

   /// <summary>
   /// Computes the Nth occurrence of <paramref name="dayOfWeek"/> in <paramref name="year"/>/<paramref name="month"/>.
   /// Positive <paramref name="occurrence"/> counts from the start of the month (1..5); negative (-1..-5) counts from the end (-1 = last).
   /// </summary>
   public static LocalDate NthDayOfWeekInMonth(int year, int month, IsoDayOfWeek dayOfWeek, int occurrence)
   {
      if (year < TimeConstants.MinYear || year > TimeConstants.MaxYear || month < 1 || month > 12)
      {
         throw new ArgumentOutOfRangeException(nameof(month), "Invalid year or month.");
      }

      if (dayOfWeek is < IsoDayOfWeek.Monday or > IsoDayOfWeek.Sunday)
      {
         throw new ArgumentOutOfRangeException(nameof(dayOfWeek), "Day of week must be Monday through Sunday.");
      }

      if (occurrence == 0 || occurrence < -5 || occurrence > 5)
      {
         throw new ArgumentOutOfRangeException(nameof(occurrence), "Occurrence must be in 1..5 or -5..-1.");
      }

      var daysInMonth = IsoCalendarMath.DaysInMonth(year, month);

      if (occurrence > 0)
      {
         var firstDow = (int)IsoCalendarMath.GetDayOfWeek(IsoCalendarMath.DaysFromCivil(year, month, 1));
         var delta = ((int)dayOfWeek - firstDow + 7) % 7;
         var day = 1 + delta + ((occurrence - 1) * 7);

         if (day > daysInMonth)
         {
            throw new ArgumentOutOfRangeException(nameof(occurrence), "Month does not contain the requested occurrence.");
         }

         return new LocalDate(year, month, day);
      }
      else
      {
         var lastDow = (int)IsoCalendarMath.GetDayOfWeek(IsoCalendarMath.DaysFromCivil(year, month, daysInMonth));
         var delta = (lastDow - (int)dayOfWeek + 7) % 7;
         var day = daysInMonth - delta + ((occurrence + 1) * 7);

         if (day < 1)
         {
            throw new ArgumentOutOfRangeException(nameof(occurrence), "Month does not contain the requested reverse occurrence.");
         }

         return new LocalDate(year, month, day);
      }
   }

   /// <summary>Computes Western Gregorian Easter Sunday for <paramref name="year"/>.</summary>
   public static LocalDate EasterSunday(int year)
   {
      if (year < TimeConstants.MinYear || year > TimeConstants.MaxYear)
      {
         throw new ArgumentOutOfRangeException(nameof(year));
      }

      IsoCalendarMath.GetEasterSunday(year, out var month, out var day);
      return new LocalDate(year, month, day);
   }

   /// <summary>Creates a <see cref="LocalDate"/> from a BCL <see cref="DateOnly"/>.</summary>
   public static LocalDate FromDateOnly(DateOnly dateOnly) => new(dateOnly.DayNumber);

   /// <summary>Creates a <see cref="LocalDate"/> from the date component of a BCL <see cref="DateTime"/>.</summary>
   public static LocalDate FromDateTime(DateTime dateTime) => new(dateTime.Year, dateTime.Month, dateTime.Day);

   /// <summary>Converts this date to a BCL <see cref="DateOnly"/>.</summary>
   public DateOnly ToDateOnly() => DateOnly.FromDayNumber(_dayNumber);

   /// <summary>Adds whole calendar days.</summary>
   public LocalDate PlusDays(int days)
   {
      var next = (long)_dayNumber + days;

      if (next < TimeConstants.MinDayNumber || next > TimeConstants.MaxDayNumber)
      {
         throw new OverflowException("Date day addition exceeded 0001-01-01..9999-12-31.");
      }

      return new LocalDate((int)next);
   }

   /// <summary>Adds whole 7-day weeks.</summary>
   public LocalDate PlusWeeks(int weeks) => PlusDays(checked(weeks * TimeConstants.DaysPerWeek));

   /// <summary>Adds calendar months, clamping the day of month to the target month's length when necessary.</summary>
   public LocalDate PlusMonths(int months)
   {
      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out var day);
      var totalMonths = ((long)(year - 1) * 12L) + (month - 1) + months;

      if (totalMonths < 0 || totalMonths > ((TimeConstants.MaxYear - 1) * 12L) + 11L)
      {
         throw new OverflowException("Date month addition exceeded 0001-01-01..9999-12-31.");
      }

      var targetYear = (int)(totalMonths / 12L) + 1;
      var targetMonth = (int)(totalMonths % 12L) + 1;
      var targetDay = Math.Min(day, IsoCalendarMath.DaysInMonth(targetYear, targetMonth));
      return new LocalDate(IsoCalendarMath.DaysFromCivil(targetYear, targetMonth, targetDay));
   }

   /// <summary>Adds calendar years, clamping February 29 to February 28 in non-leap years.</summary>
   public LocalDate PlusYears(int years) => PlusMonths(checked(years * 12));

   /// <summary>Applies the date components (years, months, weeks, days) of <paramref name="period"/> in ISO order.</summary>
   public LocalDate Plus(Period period)
   {
      if (period.HasTimeUnits)
      {
         throw new ArgumentException("Cannot add a Period containing time units to a LocalDate.", nameof(period));
      }

      var result = this;

      if (period.Years != 0)
      {
         result = result.PlusYears(period.Years);
      }

      if (period.Months != 0)
      {
         result = result.PlusMonths(period.Months);
      }

      if (period.Weeks != 0)
      {
         result = result.PlusWeeks(period.Weeks);
      }

      if (period.Days != 0)
      {
         result = result.PlusDays(period.Days);
      }

      return result;
   }

   /// <summary>Subtracts the date components of <paramref name="period"/>.</summary>
   public LocalDate Minus(Period period) => Plus(-period);

   /// <summary>Returns the first day of this date's month.</summary>
   public LocalDate StartOfMonth()
   {
      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out _);
      return new LocalDate(year, month, 1);
   }

   /// <summary>Returns the last day of this date's month.</summary>
   public LocalDate EndOfMonth()
   {
      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out _);
      return new LocalDate(year, month, IsoCalendarMath.DaysInMonth(year, month));
   }

   /// <summary>Returns the first day of this date's calendar quarter.</summary>
   public LocalDate StartOfQuarter()
   {
      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out _);
      var firstMonth = (((month - 1) / 3) * 3) + 1;
      return new LocalDate(year, firstMonth, 1);
   }

   /// <summary>Returns the last day of this date's calendar quarter.</summary>
   public LocalDate EndOfQuarter()
   {
      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out _);
      var lastMonth = (((month - 1) / 3) * 3) + 3;
      return new LocalDate(year, lastMonth, IsoCalendarMath.DaysInMonth(year, lastMonth));
   }

   /// <summary>Returns January 1 of this date's year.</summary>
   public LocalDate StartOfYear() => new(Year, 1, 1);

   /// <summary>Returns December 31 of this date's year.</summary>
   public LocalDate EndOfYear() => new(Year, 12, 31);

   /// <summary>Returns the next strictly later date falling on <paramref name="targetDayOfWeek"/>.</summary>
   public LocalDate Next(IsoDayOfWeek targetDayOfWeek)
   {
      ValidateDayOfWeek(targetDayOfWeek);
      var delta = ((int)targetDayOfWeek - (int)DayOfWeek + 7) % 7;
      return PlusDays(delta == 0 ? 7 : delta);
   }

   /// <summary>Returns the previous strictly earlier date falling on <paramref name="targetDayOfWeek"/>.</summary>
   public LocalDate Previous(IsoDayOfWeek targetDayOfWeek)
   {
      ValidateDayOfWeek(targetDayOfWeek);
      var delta = ((int)DayOfWeek - (int)targetDayOfWeek + 7) % 7;
      return PlusDays(-(delta == 0 ? 7 : delta));
   }

   /// <summary>Returns this date if it falls on <paramref name="targetDayOfWeek"/>, otherwise the next occurrence.</summary>
   public LocalDate OnOrAfter(IsoDayOfWeek targetDayOfWeek)
   {
      ValidateDayOfWeek(targetDayOfWeek);
      var delta = ((int)targetDayOfWeek - (int)DayOfWeek + 7) % 7;
      return PlusDays(delta);
   }

   /// <summary>Returns this date if it falls on <paramref name="targetDayOfWeek"/>, otherwise the previous occurrence.</summary>
   public LocalDate OnOrBefore(IsoDayOfWeek targetDayOfWeek)
   {
      ValidateDayOfWeek(targetDayOfWeek);
      var delta = ((int)DayOfWeek - (int)targetDayOfWeek + 7) % 7;
      return PlusDays(-delta);
   }

   /// <summary>Computes completed whole calendar years elapsed from this birth/start date to <paramref name="referenceDate"/>.</summary>
   public int AgeAt(LocalDate referenceDate)
   {
      Deconstruct(out var birthYear, out var birthMonth, out var birthDay);
      referenceDate.Deconstruct(out var refYear, out var refMonth, out var refDay);
      var age = refYear - birthYear;

      if (refMonth < birthMonth || (refMonth == birthMonth && refDay < birthDay))
      {
         age--;
      }

      return age;
   }

   /// <summary>Combines this date with <paramref name="time"/> into a <see cref="LocalDateTime"/>.</summary>
   public LocalDateTime At(LocalTime time) => new(this, time);

   /// <summary>Combines this date with midnight (<c>00:00:00</c>).</summary>
   public LocalDateTime AtMidnight() => new(this, LocalTime.Midnight);

   /// <summary>Combines this date with noon (<c>12:00:00</c>).</summary>
   public LocalDateTime AtNoon() => new(this, LocalTime.Noon);

   /// <summary>Returns the first valid zoned instant on this calendar date in <paramref name="zone"/> (handling midnight DST gaps safely).</summary>
   public ZonedDateTime AtStartOfDayInZone(DateTimeZone zone)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return zone.AtStartOfDay(this);
   }

   /// <summary>Combines this date with <paramref name="offset"/> into an <see cref="OffsetDate"/>.</summary>
   public OffsetDate WithOffset(UtcOffset offset) => new(this, offset);

   /// <summary>Returns the exact number of signed days from <paramref name="other"/> to this date.</summary>
   public int DaysSince(LocalDate other) => _dayNumber - other._dayNumber;

   /// <summary>Returns the earlier of two dates.</summary>
   public static LocalDate Min(LocalDate left, LocalDate right) => left._dayNumber <= right._dayNumber ? left : right;

   /// <summary>Returns the later of two dates.</summary>
   public static LocalDate Max(LocalDate left, LocalDate right) => left._dayNumber >= right._dayNumber ? left : right;

   /// <summary>Adds a calendar <see cref="Period"/> to a date.</summary>
   public static LocalDate operator +(LocalDate date, Period period) => date.Plus(period);

   /// <summary>Subtracts a calendar <see cref="Period"/> from a date.</summary>
   public static LocalDate operator -(LocalDate date, Period period) => date.Minus(period);

   /// <summary>Computes the signed day difference between two dates.</summary>
   public static int operator -(LocalDate left, LocalDate right) => left._dayNumber - right._dayNumber;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is earlier than <paramref name="right"/>.</summary>
   public static bool operator <(LocalDate left, LocalDate right) => left._dayNumber < right._dayNumber;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is earlier than or equal to <paramref name="right"/>.</summary>
   public static bool operator <=(LocalDate left, LocalDate right) => left._dayNumber <= right._dayNumber;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is later than <paramref name="right"/>.</summary>
   public static bool operator >(LocalDate left, LocalDate right) => left._dayNumber > right._dayNumber;

   /// <summary>Returns <see langword="true"/> when <paramref name="left"/> is later than or equal to <paramref name="right"/>.</summary>
   public static bool operator >=(LocalDate left, LocalDate right) => left._dayNumber >= right._dayNumber;

   /// <inheritdoc />
   public int CompareTo(LocalDate other) => _dayNumber.CompareTo(other._dayNumber);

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

      throw new FormatException("LocalDate formatting exceeded buffer capacity.");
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

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'B'))
      {
         throw new FormatException($"Unsupported LocalDate format specifier '{new string(format)}'.");
      }

      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out var day);
      var pos = 0;

      if (fmt == 'B')
      {
         if (!TimeSpanFormatHelpers.TryWriteFourDigits(destination, ref pos, year)
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, month)
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, day))
         {
            return false;
         }

         charsWritten = pos;
         return true;
      }

      if (!TimeSpanFormatHelpers.TryWriteFourDigits(destination, ref pos, year)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, month)
          || !TimeSpanFormatHelpers.TryWriteChar(destination, ref pos, '-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(destination, ref pos, day))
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

      if (format.Length > 1 || fmt is not ('G' or 'O' or 'B'))
      {
         throw new FormatException($"Unsupported LocalDate format specifier '{new string(format)}'.");
      }

      IsoCalendarMath.CivilFromDays(_dayNumber, out var year, out var month, out var day);
      var pos = 0;

      if (fmt == 'B')
      {
         if (!TimeSpanFormatHelpers.TryWriteFourDigits(utf8Destination, ref pos, year)
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, month)
             || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, day))
         {
            return false;
         }

         bytesWritten = pos;
         return true;
      }

      if (!TimeSpanFormatHelpers.TryWriteFourDigits(utf8Destination, ref pos, year)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, month)
          || !TimeSpanFormatHelpers.TryWriteByte(utf8Destination, ref pos, (byte)'-')
          || !TimeSpanFormatHelpers.TryWriteTwoDigits(utf8Destination, ref pos, day))
      {
         return false;
      }

      bytesWritten = pos;
      return true;
   }

   /// <inheritdoc />
   public static LocalDate Parse(string s, IFormatProvider? provider = null)
   {
      ArgumentNullException.ThrowIfNull(s);
      return Parse(s.AsSpan(), provider);
   }

   /// <inheritdoc />
   public static LocalDate Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
   {
      if (TryParse(s, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid ISO-8601 LocalDate format (expected YYYY-MM-DD).");
   }

   /// <inheritdoc />
   public static bool TryParse(string? s, IFormatProvider? provider, out LocalDate result)
   {
      if (s is null)
      {
         result = default;
         return false;
      }

      return TryParse(s.AsSpan(), provider, out result);
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out LocalDate result)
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
   public static LocalDate Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider = null)
   {
      if (TryParse(utf8Text, provider, out var result))
      {
         return result;
      }

      throw new FormatException("Invalid UTF-8 LocalDate format.");
   }

   /// <inheritdoc />
   public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out LocalDate result)
   {
      result = default;

      if (utf8Text.Length != 10)
      {
         return false;
      }

      Span<char> chars = stackalloc char[10];

      if (!TimeSpanFormatHelpers.TryCopyAsciiToChars(utf8Text, chars))
      {
         return false;
      }

      return TryParse(chars, provider, out result);
   }

   internal static bool TryParsePrefix(ReadOnlySpan<char> s, ref int index, out LocalDate date)
   {
      date = default;

      if (s.Length - index < 10 || s[index + 4] != '-' || s[index + 7] != '-')
      {
         return false;
      }

      if (!TimeSpanFormatHelpers.TryParseFourDigits(s, index, out var year)
          || !TimeSpanFormatHelpers.TryParseTwoDigits(s, index + 5, out var month)
          || !TimeSpanFormatHelpers.TryParseTwoDigits(s, index + 8, out var day))
      {
         return false;
      }

      if (!IsoCalendarMath.IsValidDate(year, month, day))
      {
         return false;
      }

      index += 10;
      date = new LocalDate(IsoCalendarMath.DaysFromCivil(year, month, day));
      return true;
   }

   private static void ValidateDayOfWeek(IsoDayOfWeek dayOfWeek)
   {
      if (dayOfWeek is < IsoDayOfWeek.Monday or > IsoDayOfWeek.Sunday)
      {
         throw new ArgumentOutOfRangeException(nameof(dayOfWeek), dayOfWeek, "Day of week must be Monday through Sunday.");
      }
   }
}
