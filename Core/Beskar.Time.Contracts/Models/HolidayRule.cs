using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Immutable holiday definition supporting fixed annual dates, floating Nth-weekday rules, and Easter-relative offsets.
/// </summary>
public sealed class HolidayRule
{
   private readonly byte _kind;
   private readonly AnnualDate _fixedDate;
   private readonly int _month;
   private readonly IsoDayOfWeek _dayOfWeek;
   private readonly int _occurrenceOrEasterOffset;

   /// <summary>Gets the descriptive holiday name.</summary>
   public string Name { get; }

   /// <summary>Gets the observed-day shifting rule when the holiday falls on a weekend.</summary>
   public ObservedRule ObservedRule { get; }

   /// <summary>Gets the optional inclusive first year this holiday applies.</summary>
   public int? FirstYear { get; }

   /// <summary>Gets the optional inclusive last year this holiday applies.</summary>
   public int? LastYear { get; }

   private HolidayRule(
      string name,
      byte kind,
      AnnualDate fixedDate,
      int month,
      IsoDayOfWeek dayOfWeek,
      int occurrenceOrEasterOffset,
      ObservedRule observedRule,
      int? firstYear,
      int? lastYear)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(name);

      if (firstYear.HasValue && lastYear.HasValue && firstYear.Value > lastYear.Value)
      {
         throw new ArgumentException("FirstYear must not be greater than LastYear.", nameof(lastYear));
      }

      Name = name;
      _kind = kind;
      _fixedDate = fixedDate;
      _month = month;
      _dayOfWeek = dayOfWeek;
      _occurrenceOrEasterOffset = occurrenceOrEasterOffset;
      ObservedRule = observedRule;
      FirstYear = firstYear;
      LastYear = lastYear;
   }

   /// <summary>Creates a fixed annual holiday (for example Christmas Day on December 25).</summary>
   public static HolidayRule Fixed(
      string name,
      AnnualDate annualDate,
      ObservedRule observedRule = ObservedRule.None,
      int? firstYear = null,
      int? lastYear = null)
      => new(name, 0, annualDate, 0, IsoDayOfWeek.None, 0, observedRule, firstYear, lastYear);

   /// <summary>Creates a floating Nth-weekday holiday (for example 4th Thursday of November or last Monday of May with occurrence = -1).</summary>
   public static HolidayRule Floating(
      string name,
      int month,
      IsoDayOfWeek dayOfWeek,
      int occurrence,
      int? firstYear = null,
      int? lastYear = null)
   {
      if (month < 1 || month > 12)
      {
         throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");
      }

      if (dayOfWeek is < IsoDayOfWeek.Monday or > IsoDayOfWeek.Sunday)
      {
         throw new ArgumentOutOfRangeException(nameof(dayOfWeek), "Day of week must be Monday through Sunday.");
      }

      if (occurrence == 0 || occurrence < -5 || occurrence > 5)
      {
         throw new ArgumentOutOfRangeException(nameof(occurrence), "Occurrence must be 1..5 or -5..-1.");
      }

      return new HolidayRule(name, 1, default, month, dayOfWeek, occurrence, ObservedRule.None, firstYear, lastYear);
   }

   /// <summary>Creates a holiday relative to Western Gregorian Easter Sunday (for example Good Friday = -2, Easter Monday = +1, Ascension = +39, Whit Monday = +50).</summary>
   public static HolidayRule EasterOffset(
      string name,
      int offsetDays,
      int? firstYear = null,
      int? lastYear = null)
      => new(name, 2, default, 0, IsoDayOfWeek.None, offsetDays, ObservedRule.None, firstYear, lastYear);

   /// <summary>Computes the observed holiday date in <paramref name="year"/>, or <see langword="null"/> if outside effective year bounds.</summary>
   public LocalDate? ResolveForYear(int year)
   {
      if (year < TimeConstants.MinYear
          || year > TimeConstants.MaxYear
          || (FirstYear.HasValue && year < FirstYear.Value)
          || (LastYear.HasValue && year > LastYear.Value))
      {
         return null;
      }

      LocalDate raw;

      if (_kind == 0)
      {
         if (!_fixedDate.IsValidYear(year))
         {
            return null;
         }

         raw = _fixedDate.InYear(year);
      }
      else if (_kind == 1)
      {
         var daysInMonth = IsoCalendarMath.DaysInMonth(year, _month);

         if (_occurrenceOrEasterOffset > 0)
         {
            var firstDow = (int)IsoCalendarMath.GetDayOfWeek(IsoCalendarMath.DaysFromCivil(year, _month, 1));
            var delta = ((int)_dayOfWeek - firstDow + 7) % 7;
            var day = 1 + delta + ((_occurrenceOrEasterOffset - 1) * 7);

            if (day > daysInMonth)
            {
               return null;
            }

            raw = new LocalDate(year, _month, day);
         }
         else
         {
            var lastDow = (int)IsoCalendarMath.GetDayOfWeek(IsoCalendarMath.DaysFromCivil(year, _month, daysInMonth));
            var delta = (lastDow - (int)_dayOfWeek + 7) % 7;
            var day = daysInMonth - delta + ((_occurrenceOrEasterOffset + 1) * 7);

            if (day < 1)
            {
               return null;
            }

            raw = new LocalDate(year, _month, day);
         }
      }
      else
      {
         var easter = LocalDate.EasterSunday(year);
         var targetDayNumber = (long)easter.DayNumber + _occurrenceOrEasterOffset;

         if (targetDayNumber < TimeConstants.MinDayNumber || targetDayNumber > TimeConstants.MaxDayNumber)
         {
            return null;
         }

         raw = LocalDate.FromDayNumber((int)targetDayNumber);
      }

      return ApplyObservedRule(raw, ObservedRule);
   }

   private static LocalDate? ApplyObservedRule(LocalDate date, ObservedRule rule)
   {
      if (rule == ObservedRule.None)
      {
         return date;
      }

      var shift = (date.DayOfWeek, rule) switch
      {
         (IsoDayOfWeek.Saturday, ObservedRule.NearestWeekday) => -1,
         (IsoDayOfWeek.Sunday, ObservedRule.NearestWeekday) => 1,
         (IsoDayOfWeek.Saturday, ObservedRule.NextMonday) => 2,
         (IsoDayOfWeek.Sunday, ObservedRule.NextMonday) => 1,
         (IsoDayOfWeek.Saturday, ObservedRule.PreviousFriday) => -1,
         (IsoDayOfWeek.Sunday, ObservedRule.PreviousFriday) => -2,
         _ => 0
      };

      if (shift == 0)
      {
         return date;
      }

      var targetDayNumber = (long)date.DayNumber + shift;

      if (targetDayNumber < TimeConstants.MinDayNumber || targetDayNumber > TimeConstants.MaxDayNumber)
      {
         return null;
      }

      return LocalDate.FromDayNumber((int)targetDayNumber);
   }
}
