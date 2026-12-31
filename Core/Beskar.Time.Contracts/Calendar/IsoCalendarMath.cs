using System.Runtime.CompilerServices;
using Beskar.Time.Contracts.Enums;

namespace Beskar.Time.Contracts.Calendar;

/// <summary>
/// Allocation-free O(1) proleptic Gregorian calendar, ISO-8601 week, Easter, and floor-division arithmetic helpers.
/// </summary>
public static class IsoCalendarMath
{
   private static ReadOnlySpan<byte> DaysInMonthNonLeap => [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

   private static ReadOnlySpan<byte> DaysInMonthLeap => [31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

   private static ReadOnlySpan<ushort> DaysToMonthNonLeap => [0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334, 365];

   private static ReadOnlySpan<ushort> DaysToMonthLeap => [0, 31, 60, 91, 121, 152, 182, 213, 244, 274, 305, 335, 366];

   /// <summary>Returns <see langword="true"/> when <paramref name="year"/> is a proleptic Gregorian leap year.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsLeapYear(int year)
      => (year & 3) == 0 && (year % 100 != 0 || year % 400 == 0);

   /// <summary>Returns the number of days in the specified month (1..12) of <paramref name="year"/>.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int DaysInMonth(int year, int month)
   {
      if ((uint)(month - 1) >= 12)
      {
         throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between 1 and 12.");
      }

      return IsLeapYear(year) ? DaysInMonthLeap[month - 1] : DaysInMonthNonLeap[month - 1];
   }

   /// <summary>Returns 366 for leap years and 365 for common years.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int DaysInYear(int year)
      => IsLeapYear(year) ? 366 : 365;

   /// <summary>Returns <see langword="true"/> when <paramref name="year"/>, <paramref name="month"/>, and <paramref name="day"/> form a valid ISO date.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static bool IsValidDate(int year, int month, int day)
      => year >= TimeConstants.MinYear
         && year <= TimeConstants.MaxYear
         && month >= 1
         && month <= 12
         && day >= 1
         && day <= DaysInMonth(year, month);

   /// <summary>Converts a valid proleptic Gregorian date to its zero-based day number since 0001-01-01 in O(1) time.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int DaysFromCivil(int year, int month, int day)
   {
      var y = year - (month <= 2 ? 1 : 0);
      var era = y / 400;
      var yoe = y - (era * 400);
      var doy = ((153 * (month + (month > 2 ? -3 : 9))) + 2) / 5 + day - 1;
      var doe = (yoe * 365) + (yoe / 4) - (yoe / 100) + doy;

      return (era * 146_097) + doe - 306;
   }

   /// <summary>Converts a zero-based day number since 0001-01-01 back into its proleptic Gregorian components in O(1) time.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static void CivilFromDays(int dayNumber, out int year, out int month, out int day)
   {
      var z = dayNumber + 306;
      var era = z / 146_097;
      var doe = z - (era * 146_097);
      var yoe = (doe - (doe / 1_460) + (doe / 36_524) - (doe / 146_096)) / 365;
      var y = yoe + (era * 400);
      var doy = doe - ((365 * yoe) + (yoe / 4) - (yoe / 100));
      var mp = ((5 * doy) + 2) / 153;

      day = doy - (((153 * mp) + 2) / 5) + 1;
      month = mp + (mp < 10 ? 3 : -9);
      year = y + (month <= 2 ? 1 : 0);
   }

   /// <summary>Returns the 1-based day of year (1..366) for the given valid date components.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static int GetDayOfYear(int year, int month, int day)
   {
      if ((uint)(month - 1) >= 12)
      {
         throw new ArgumentOutOfRangeException(nameof(month), month, "Month must be between 1 and 12.");
      }

      return (IsLeapYear(year) ? DaysToMonthLeap[month - 1] : DaysToMonthNonLeap[month - 1]) + day;
   }

   /// <summary>Returns the ISO-8601 day of week for a zero-based day number since 0001-01-01 (Monday).</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static IsoDayOfWeek GetDayOfWeek(int dayNumber)
      => (IsoDayOfWeek)((dayNumber % 7) + 1);

   /// <summary>Converts a <see cref="DayOfWeek"/> to an <see cref="IsoDayOfWeek"/>.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static IsoDayOfWeek ToIsoDayOfWeek(DayOfWeek dayOfWeek)
      => dayOfWeek == DayOfWeek.Sunday ? IsoDayOfWeek.Sunday : (IsoDayOfWeek)(int)dayOfWeek;

   /// <summary>Converts an <see cref="IsoDayOfWeek"/> to a <see cref="DayOfWeek"/>.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static DayOfWeek ToBclDayOfWeek(IsoDayOfWeek dayOfWeek)
      => dayOfWeek == IsoDayOfWeek.Sunday ? DayOfWeek.Sunday : (DayOfWeek)(int)dayOfWeek;

   /// <summary>Converts an <see cref="IsoDayOfWeek"/> into its single-bit <see cref="DayOfWeekMask"/> flag.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static DayOfWeekMask ToDayOfWeekMask(IsoDayOfWeek dayOfWeek)
      => dayOfWeek is >= IsoDayOfWeek.Monday and <= IsoDayOfWeek.Sunday
         ? (DayOfWeekMask)(1 << ((int)dayOfWeek - 1))
         : DayOfWeekMask.None;

   /// <summary>Returns the number of ISO-8601 weeks (52 or 53) in <paramref name="isoWeekYear"/>.</summary>
   public static int GetIsoWeeksInYear(int isoWeekYear)
   {
      var jan1Dow = GetDayOfWeek(DaysFromCivil(isoWeekYear, 1, 1));
      var dec31Dow = GetDayOfWeek(DaysFromCivil(isoWeekYear, 12, 31));

      return jan1Dow == IsoDayOfWeek.Thursday || dec31Dow == IsoDayOfWeek.Thursday ? 53 : 52;
   }

   /// <summary>Computes the ISO-8601 week-numbering year and week of year (1..53) for a day number.</summary>
   public static void GetIsoWeek(int dayNumber, out int isoWeekYear, out int isoWeekOfYear)
   {
      CivilFromDays(dayNumber, out var year, out var month, out var day);
      var doy = GetDayOfYear(year, month, day);
      var dow = (int)GetDayOfWeek(dayNumber);
      var rawWeek = (doy - dow + 10) / 7;

      if (rawWeek < 1)
      {
         isoWeekYear = year - 1;
         isoWeekOfYear = GetIsoWeeksInYear(isoWeekYear);
         return;
      }

      var maxWeeks = GetIsoWeeksInYear(year);

      if (rawWeek > maxWeeks)
      {
         isoWeekYear = year + 1;
         isoWeekOfYear = 1;
         return;
      }

      isoWeekYear = year;
      isoWeekOfYear = rawWeek;
   }

   /// <summary>Computes the zero-based day number for an ISO-8601 week year, week number, and day of week.</summary>
   public static bool TryGetDayNumberFromIsoWeek(int isoWeekYear, int isoWeek, IsoDayOfWeek dayOfWeek, out int dayNumber)
   {
      dayNumber = 0;

      if (isoWeekYear < TimeConstants.MinYear
          || isoWeekYear > TimeConstants.MaxYear
          || dayOfWeek is < IsoDayOfWeek.Monday or > IsoDayOfWeek.Sunday)
      {
         return false;
      }

      var maxWeeks = GetIsoWeeksInYear(isoWeekYear);

      if (isoWeek < 1 || isoWeek > maxWeeks)
      {
         return false;
      }

      var jan4Day = DaysFromCivil(isoWeekYear, 1, 4);
      var jan4Dow = (int)GetDayOfWeek(jan4Day);
      var week1Monday = jan4Day - (jan4Dow - 1);
      var computed = week1Monday + ((isoWeek - 1) * 7) + ((int)dayOfWeek - 1);

      if (computed < TimeConstants.MinDayNumber || computed > TimeConstants.MaxDayNumber)
      {
         return false;
      }

      dayNumber = computed;
      return true;
   }

   /// <summary>Computes Western Gregorian Easter Sunday for <paramref name="year"/> using the Meeus/Jones/Butcher algorithm.</summary>
   public static void GetEasterSunday(int year, out int month, out int day)
   {
      var a = year % 19;
      var b = year / 100;
      var c = year % 100;
      var d = b / 4;
      var e = b % 4;
      var f = (b + 8) / 25;
      var g = (b - f + 1) / 3;
      var h = ((19 * a) + b - d - g + 15) % 30;
      var i = c / 4;
      var k = c % 100;
      var l = (32 + (2 * e) + (2 * i) - h - k) % 7;
      var m = (a + (11 * h) + (22 * l)) / 451;
      var sum = h + l - (7 * m) + 114;

      month = sum / 31;
      day = (sum % 31) + 1;
   }

   /// <summary>Floor-divides <paramref name="dividend"/> by positive <paramref name="divisor"/> and outputs a non-negative remainder.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static long FloorDivRem(long dividend, long divisor, out long remainder)
   {
      var quotient = dividend / divisor;
      remainder = dividend % divisor;

      if (remainder < 0)
      {
         remainder += divisor;
         quotient--;
      }

      return quotient;
   }

   /// <summary>Floor-divides <paramref name="dividend"/> by positive <paramref name="divisor"/> and outputs a non-negative remainder.</summary>
   [MethodImpl(MethodImplOptions.AggressiveInlining)]
   public static Int128 FloorDivRem(Int128 dividend, long divisor, out long remainder)
   {
      var quotient = dividend / divisor;
      var rem = (long)(dividend % divisor);

      if (rem < 0)
      {
         rem += divisor;
         quotient--;
      }

      remainder = rem;
      return quotient;
   }
}
