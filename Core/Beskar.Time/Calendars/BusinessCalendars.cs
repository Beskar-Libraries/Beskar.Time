using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Calendars;

/// <summary>
/// Built-in immutable <see cref="BusinessCalendar"/> presets for common international financial and national schedules.
/// </summary>
public static class BusinessCalendars
{
   /// <summary>Monday-Friday ISO weekdays with no public holidays (09:00-17:00).</summary>
   public static BusinessCalendar IsoWeekdays { get; } = BusinessCalendar.CreateBuilder("ISO-Weekdays")
      .WithWeekend(DayOfWeekMask.Weekend)
      .WithBusinessHours(BusinessHoursWindow.StandardNineToFive)
      .Build();

   /// <summary>European Central Bank TARGET2 / SEPA settlement calendar (New Year, Good Friday, Easter Monday, Labour Day, Christmas, Boxing Day).</summary>
   public static BusinessCalendar Target2 { get; } = BusinessCalendar.CreateBuilder("TARGET2")
      .WithWeekend(DayOfWeekMask.Weekend)
      .WithBusinessHours(new LocalTime(7, 0), new LocalTime(18, 0), DayOfWeekMask.Weekdays)
      .AddFixedHoliday("New Year's Day", 1, 1)
      .AddEasterOffsetHoliday("Good Friday", -2)
      .AddEasterOffsetHoliday("Easter Monday", 1)
      .AddFixedHoliday("Labour Day", 5, 1)
      .AddFixedHoliday("Christmas Day", 12, 25)
      .AddFixedHoliday("Christmas Holiday", 12, 26)
      .Build();

   /// <summary>Germany nationwide statutory public holidays (08:00-17:00).</summary>
   public static BusinessCalendar GermanyNational { get; } = BusinessCalendar.CreateBuilder("DE-National")
      .WithWeekend(DayOfWeekMask.Weekend)
      .WithBusinessHours(new LocalTime(8, 0), new LocalTime(17, 0), DayOfWeekMask.Weekdays)
      .AddFixedHoliday("Neujahr", 1, 1)
      .AddEasterOffsetHoliday("Karfreitag", -2)
      .AddEasterOffsetHoliday("Ostermontag", 1)
      .AddFixedHoliday("Tag der Arbeit", 5, 1)
      .AddEasterOffsetHoliday("Christi Himmelfahrt", 39)
      .AddEasterOffsetHoliday("Pfingstmontag", 50)
      .AddFixedHoliday("Tag der Deutschen Einheit", 10, 3)
      .AddFixedHoliday("1. Weihnachtstag", 12, 25)
      .AddFixedHoliday("2. Weihnachtstag", 12, 26)
      .Build();

   /// <summary>United States federal holidays with weekend observed-day shifting (09:00-17:00).</summary>
   public static BusinessCalendar UnitedStatesFederal { get; } = BusinessCalendar.CreateBuilder("US-Federal")
      .WithWeekend(DayOfWeekMask.Weekend)
      .WithBusinessHours(BusinessHoursWindow.StandardNineToFive)
      .AddFixedHoliday("New Year's Day", 1, 1, ObservedRule.NearestWeekday)
      .AddFloatingHoliday("Martin Luther King Jr. Day", 1, IsoDayOfWeek.Monday, 3, firstYear: 1986)
      .AddFloatingHoliday("Washington's Birthday", 2, IsoDayOfWeek.Monday, 3)
      .AddFloatingHoliday("Memorial Day", 5, IsoDayOfWeek.Monday, -1)
      .AddFixedHoliday("Juneteenth", 6, 19, ObservedRule.NearestWeekday, firstYear: 2021)
      .AddFixedHoliday("Independence Day", 7, 4, ObservedRule.NearestWeekday)
      .AddFloatingHoliday("Labor Day", 9, IsoDayOfWeek.Monday, 1)
      .AddFloatingHoliday("Columbus Day", 10, IsoDayOfWeek.Monday, 2)
      .AddFixedHoliday("Veterans Day", 11, 11, ObservedRule.NearestWeekday)
      .AddFloatingHoliday("Thanksgiving Day", 11, IsoDayOfWeek.Thursday, 4)
      .AddFixedHoliday("Christmas Day", 12, 25, ObservedRule.NearestWeekday)
      .Build();
}
