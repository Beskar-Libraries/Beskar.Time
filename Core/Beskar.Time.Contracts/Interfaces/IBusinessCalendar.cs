using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Contracts.Interfaces;

/// <summary>
/// Calendar defining working days, weekend rules, holidays, and optional business-hours SLA arithmetic.
/// </summary>
public interface IBusinessCalendar
{
   /// <summary>Gets the calendar name (for example <c>DE-National</c> or <c>TARGET2</c>).</summary>
   public string Name { get; }

   /// <summary>Gets the non-working weekend days bitmask.</summary>
   public DayOfWeekMask WeekendDays { get; }

   /// <summary>Gets the configured daily operating hours window.</summary>
   public BusinessHoursWindow BusinessHours { get; }

   /// <summary>Returns <see langword="true"/> when <paramref name="date"/> is an observed holiday.</summary>
   public bool IsHoliday(LocalDate date);

   /// <summary>Returns <see langword="true"/> when <paramref name="date"/> is a working business day.</summary>
   public bool IsBusinessDay(LocalDate date);

   /// <summary>Adds signed <paramref name="businessDays"/> skipping weekends and holidays.</summary>
   public LocalDate AddBusinessDays(LocalDate date, int businessDays);

   /// <summary>Counts inclusive business days contained within <paramref name="interval"/>.</summary>
   public int CountBusinessDays(DateInterval interval);

   /// <summary>Returns <paramref name="date"/> if it is a business day, or the next following business day.</summary>
   public LocalDate OnOrAfterBusinessDay(LocalDate date);

   /// <summary>Returns the strictly next business day after <paramref name="date"/>.</summary>
   public LocalDate NextBusinessDay(LocalDate date);

   /// <summary>Returns the strictly previous business day before <paramref name="date"/>.</summary>
   public LocalDate PreviousBusinessDay(LocalDate date);

   /// <summary>Returns <see langword="true"/> when <paramref name="zonedDateTime"/> falls on a business day within operating hours.</summary>
   public bool IsWithinBusinessHours(ZonedDateTime zonedDateTime);

   /// <summary>Advances <paramref name="start"/> by non-negative working <paramref name="workingDuration"/> across business days and DST transitions.</summary>
   public ZonedDateTime AddBusinessDuration(ZonedDateTime start, Duration workingDuration);
}
