using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Calendars;

/// <summary>
/// Fluent builder for constructing immutable <see cref="BusinessCalendar"/> instances.
/// </summary>
public sealed class BusinessCalendarBuilder
{
   private readonly string _name;
   private readonly List<HolidayRule> _rules = [];
   private readonly HashSet<LocalDate> _extraHolidays = [];
   private readonly HashSet<LocalDate> _workingDayOverrides = [];

   private DayOfWeekMask _weekendDays = DayOfWeekMask.Weekend;
   private BusinessHoursWindow _businessHours = BusinessHoursWindow.StandardNineToFive;

   /// <summary>Initializes a new <see cref="BusinessCalendarBuilder"/>.</summary>
   public BusinessCalendarBuilder(string name)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(name);
      _name = name;
   }

   /// <summary>Configures non-working weekend days (default Saturday and Sunday).</summary>
   public BusinessCalendarBuilder WithWeekend(DayOfWeekMask weekendDays)
   {
      if ((weekendDays & ~DayOfWeekMask.All) != 0)
      {
         throw new ArgumentOutOfRangeException(nameof(weekendDays), weekendDays, "WeekendDays contains unrecognized day-of-week flags.");
      }

      if (weekendDays == DayOfWeekMask.All)
      {
         throw new ArgumentException("WeekendDays cannot exclude every day of the week.", nameof(weekendDays));
      }

      _weekendDays = weekendDays;
      return this;
   }

   /// <summary>Configures daily operating hours for SLA calculations.</summary>
   public BusinessCalendarBuilder WithBusinessHours(BusinessHoursWindow businessHours)
   {
      _businessHours = businessHours;
      return this;
   }

   /// <summary>Configures daily operating hours using open and close times.</summary>
   public BusinessCalendarBuilder WithBusinessHours(LocalTime openTime, LocalTime closeTime, DayOfWeekMask activeDays = DayOfWeekMask.Weekdays)
      => WithBusinessHours(new BusinessHoursWindow(openTime, closeTime, activeDays));

   /// <summary>Adds a fixed annual holiday rule.</summary>
   public BusinessCalendarBuilder AddFixedHoliday(
      string name,
      int month,
      int day,
      ObservedRule observedRule = ObservedRule.None,
      int? firstYear = null,
      int? lastYear = null)
   {
      _rules.Add(HolidayRule.Fixed(name, new AnnualDate(month, day), observedRule, firstYear, lastYear));
      return this;
   }

   /// <summary>Adds a floating Nth-weekday holiday rule.</summary>
   public BusinessCalendarBuilder AddFloatingHoliday(
      string name,
      int month,
      IsoDayOfWeek dayOfWeek,
      int occurrence,
      int? firstYear = null,
      int? lastYear = null)
   {
      _rules.Add(HolidayRule.Floating(name, month, dayOfWeek, occurrence, firstYear, lastYear));
      return this;
   }

   /// <summary>Adds an Easter-relative holiday rule (for example Good Friday = -2, Easter Monday = +1).</summary>
   public BusinessCalendarBuilder AddEasterOffsetHoliday(
      string name,
      int offsetDays,
      int? firstYear = null,
      int? lastYear = null)
   {
      _rules.Add(HolidayRule.EasterOffset(name, offsetDays, firstYear, lastYear));
      return this;
   }

   /// <summary>Adds a pre-constructed <see cref="HolidayRule"/>.</summary>
   public BusinessCalendarBuilder AddRule(HolidayRule rule)
   {
      ArgumentNullException.ThrowIfNull(rule);
      _rules.Add(rule);
      return this;
   }

   /// <summary>Adds a specific one-off holiday date.</summary>
   public BusinessCalendarBuilder AddExtraHoliday(LocalDate date)
   {
      _extraHolidays.Add(date);
      _workingDayOverrides.Remove(date);
      return this;
   }

   /// <summary>Marks a specific date as an explicit working day overriding weekend or holiday rules.</summary>
   public BusinessCalendarBuilder AddWorkingDayOverride(LocalDate date)
   {
      _workingDayOverrides.Add(date);
      _extraHolidays.Remove(date);
      return this;
   }

   /// <summary>Builds the immutable <see cref="BusinessCalendar"/>.</summary>
   public BusinessCalendar Build()
   {
      var workableMask = (DayOfWeekMask)((byte)~_weekendDays & (byte)_businessHours.ActiveDays & (byte)DayOfWeekMask.All);

      if (workableMask == DayOfWeekMask.None)
      {
         throw new InvalidOperationException("BusinessCalendar configuration leaves no workable day of the week intersecting BusinessHours.ActiveDays and non-weekend days.");
      }

      return new BusinessCalendar(
         _name,
         _weekendDays,
         _businessHours,
         [.. _rules],
         [.. _extraHolidays],
         [.. _workingDayOverrides]);
   }
}
