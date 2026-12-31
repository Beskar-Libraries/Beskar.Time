using Beskar.Time.Contracts.Enums;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Daily operating hours window <c>[OpenTime, CloseTime)</c> used for business-hours and SLA calculations.
/// </summary>
public readonly record struct BusinessHoursWindow
{
   /// <summary>Standard 09:00 to 17:00 Monday-Friday business hours.</summary>
   public static BusinessHoursWindow StandardNineToFive { get; } = new(new LocalTime(9, 0), new LocalTime(17, 0), DayOfWeekMask.Weekdays);

   /// <summary>Gets the inclusive daily opening time.</summary>
   public LocalTime OpenTime { get; }

   /// <summary>Gets the exclusive daily closing time (strictly greater than <see cref="OpenTime"/>).</summary>
   public LocalTime CloseTime { get; }

   /// <summary>Gets the active days of the week for this operating window.</summary>
   public DayOfWeekMask ActiveDays { get; }

   /// <summary>Initializes a new <see cref="BusinessHoursWindow"/>.</summary>
   public BusinessHoursWindow(LocalTime openTime, LocalTime closeTime, DayOfWeekMask activeDays = DayOfWeekMask.Weekdays)
   {
      if (openTime >= closeTime)
      {
         throw new ArgumentException("OpenTime must be strictly earlier than CloseTime.", nameof(closeTime));
      }

      if (activeDays == DayOfWeekMask.None || (activeDays & ~DayOfWeekMask.All) != 0)
      {
         throw new ArgumentException("ActiveDays must specify one or more valid days of the week.", nameof(activeDays));
      }

      OpenTime = openTime;
      CloseTime = closeTime;
      ActiveDays = activeDays;
   }

   /// <summary>Gets the daily working duration.</summary>
   public Duration DailyDuration => CloseTime - OpenTime;
}
