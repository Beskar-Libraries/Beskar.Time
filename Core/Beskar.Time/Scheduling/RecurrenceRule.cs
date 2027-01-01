using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Scheduling;

/// <summary>
/// Immutable calendar-aware recurrence rule supporting minutely, hourly, daily, weekly, monthly, and yearly cadences with DST-safe resolution.
/// </summary>
public sealed class RecurrenceRule
{
   /// <summary>Gets the base recurrence frequency.</summary>
   public RecurrenceFrequency Frequency { get; }

   /// <summary>Gets the positive interval between cadence steps (default 1).</summary>
   public int Interval { get; }

   /// <summary>Gets the optional weekday filter mask used by weekly or daily schedules.</summary>
   public DayOfWeekMask ByDay { get; }

   /// <summary>Gets the optional day of month (1..31, or -1 for last day of month) used by monthly/yearly schedules.</summary>
   public int? ByMonthDay { get; }

   /// <summary>Gets the optional weekday occurrence within a month (1..5 or -1 for last) paired with <see cref="ByWeekday"/>.</summary>
   public int? ByWeekdayOccurrence { get; }

   /// <summary>Gets the optional weekday paired with <see cref="ByWeekdayOccurrence"/>.</summary>
   public IsoDayOfWeek ByWeekday { get; }

   /// <summary>Gets the optional maximum occurrence count.</summary>
   public int? MaxCount { get; }

   /// <summary>Gets the optional inclusive UTC end instant.</summary>
   public Instant? Until { get; }

   /// <summary>Gets the DST resolution mode applied to wall-clock occurrences.</summary>
   public TransitionResolveMode ResolveMode { get; }

   internal RecurrenceRule(
      RecurrenceFrequency frequency,
      int interval,
      DayOfWeekMask byDay,
      int? byMonthDay,
      int? byWeekdayOccurrence,
      IsoDayOfWeek byWeekday,
      int? maxCount,
      Instant? until,
      TransitionResolveMode resolveMode)
   {
      Frequency = frequency;
      Interval = interval;
      ByDay = byDay;
      ByMonthDay = byMonthDay;
      ByWeekdayOccurrence = byWeekdayOccurrence;
      ByWeekday = byWeekday;
      MaxCount = maxCount;
      Until = until;
      ResolveMode = resolveMode;
   }

   /// <summary>Creates a new fluent <see cref="RecurrenceRuleBuilder"/> for <paramref name="frequency"/>.</summary>
   public static RecurrenceRuleBuilder Create(RecurrenceFrequency frequency) => new(frequency);

   /// <summary>Returns the first occurrence strictly after <paramref name="after"/> in a series anchored at <paramref name="start"/>, or <see langword="null"/> if none exists.</summary>
   public ZonedDateTime? GetNextOccurrence(ZonedDateTime start, ZonedDateTime after, int hardLimit = 100_000)
   {
      var afterInstant = after.ToInstant();

      foreach (var occurrence in EnumerateOccurrences(start, hardLimit))
      {
         if (occurrence.ToInstant() > afterInstant)
         {
            return occurrence;
         }
      }

      return null;
   }

   /// <summary>Enumerates matching occurrences starting from <paramref name="start"/> (inclusive when matching).</summary>
   public IEnumerable<ZonedDateTime> EnumerateOccurrences(ZonedDateTime start, int hardLimit = 10_000)
   {
      if (hardLimit <= 0)
      {
         throw new ArgumentOutOfRangeException(nameof(hardLimit));
      }

      var limit = MaxCount.HasValue ? Math.Min(MaxCount.Value, hardLimit) : hardLimit;
      var yielded = 0;
      var zone = start.Zone;
      var startInstant = start.ToInstant();
      var anchorTime = start.TimeOfDay;

      if (Frequency is RecurrenceFrequency.Minutely or RecurrenceFrequency.Hourly)
      {
         var step = Frequency == RecurrenceFrequency.Minutely
            ? Duration.FromMinutes(Interval)
            : Duration.FromHours(Interval);

         var current = startInstant;

         while (yielded < limit)
         {
            if (Until.HasValue && current > Until.Value)
            {
               yield break;
            }

            var zoned = current.TryInZone(zone);

            if (zoned.Failed)
            {
               yield break;
            }

            yield return zoned.Success;
            yielded++;

            var next = current.TryPlus(step);

            if (next.Failed)
            {
               yield break;
            }

            current = next.Success;
         }

         yield break;
      }

      if (Frequency == RecurrenceFrequency.Daily)
      {
         var date = start.Date;

         for (var guard = 0; guard < 100_000 && yielded < limit; guard++)
         {
            if (ByDay == DayOfWeekMask.None || (ByDay & IsoCalendarMath.ToDayOfWeekMask(date.DayOfWeek)) != 0)
            {
               var resolved = zone.MapLocal(date.At(anchorTime)).TryResolve(ResolveMode);

               if (resolved.HasValue)
               {
                  var inst = resolved.Success.ToInstant();

                  if (Until.HasValue && inst > Until.Value)
                  {
                     yield break;
                  }

                  if (inst >= startInstant)
                  {
                     yield return resolved.Success;
                     yielded++;
                  }
               }
               else if (resolved.Error.Code == TimeErrorCode.OutOfRange && date.Year == TimeConstants.MaxYear)
               {
                  yield break;
               }
            }

            if ((long)date.DayNumber + Interval > TimeConstants.MaxDayNumber)
            {
               yield break;
            }

            date = date.PlusDays(Interval);
         }

         yield break;
      }

      if (Frequency == RecurrenceFrequency.Weekly)
      {
         var activeMask = ByDay != DayOfWeekMask.None ? ByDay : IsoCalendarMath.ToDayOfWeekMask(start.DayOfWeek);
         var weekMonday = start.Date.OnOrBefore(IsoDayOfWeek.Monday);

         for (var guard = 0; guard < 50_000 && yielded < limit; guard++)
         {
            for (var d = 0; d < 7 && yielded < limit; d++)
            {
               if ((long)weekMonday.DayNumber + d > TimeConstants.MaxDayNumber)
               {
                  yield break;
               }

               var candidateDate = weekMonday.PlusDays(d);

               if (candidateDate < start.Date)
               {
                  continue;
               }

               if ((activeMask & IsoCalendarMath.ToDayOfWeekMask(candidateDate.DayOfWeek)) == 0)
               {
                  continue;
               }

               var resolved = zone.MapLocal(candidateDate.At(anchorTime)).TryResolve(ResolveMode);

               if (!resolved.HasValue)
               {
                  if (resolved.Error.Code == TimeErrorCode.OutOfRange && candidateDate.Year == TimeConstants.MaxYear)
                  {
                     yield break;
                  }

                  continue;
               }

               var inst = resolved.Success.ToInstant();

               if (Until.HasValue && inst > Until.Value)
               {
                  yield break;
               }

               if (inst >= startInstant)
               {
                  yield return resolved.Success;
                  yielded++;
               }
            }

            if ((long)weekMonday.DayNumber + ((long)Interval * TimeConstants.DaysPerWeek) > TimeConstants.MaxDayNumber)
            {
               yield break;
            }

            weekMonday = weekMonday.PlusWeeks(Interval);
         }

         yield break;
      }

      if (Frequency == RecurrenceFrequency.Monthly)
      {
         var currentYm = start.Date.ToYearMonth();

         for (var guard = 0; guard < 20_000 && yielded < limit; guard++)
         {
            var candidateDate = ResolveMonthlyDate(currentYm, start.Day);

            if (candidateDate.HasValue && candidateDate.Value >= start.Date)
            {
               var resolved = zone.MapLocal(candidateDate.Value.At(anchorTime)).TryResolve(ResolveMode);

               if (resolved.HasValue)
               {
                  var inst = resolved.Success.ToInstant();

                  if (Until.HasValue && inst > Until.Value)
                  {
                     yield break;
                  }

                  if (inst >= startInstant)
                  {
                     yield return resolved.Success;
                     yielded++;
                  }
               }
               else if (resolved.Error.Code == TimeErrorCode.OutOfRange && candidateDate.Value.Year == TimeConstants.MaxYear)
               {
                  yield break;
               }
            }

            if (YearMonth.MaxValue - currentYm < Interval)
            {
               yield break;
            }

            currentYm = currentYm.PlusMonths(Interval);
         }

         yield break;
      }

      var year = start.Year;

      for (var guard = 0; guard < 5_000 && yielded < limit && year <= TimeConstants.MaxYear; guard++)
      {
         var ym = new YearMonth(year, start.Month);
         var candidateDate = ResolveMonthlyDate(ym, start.Day);

         if (candidateDate.HasValue && candidateDate.Value >= start.Date)
         {
            var resolved = zone.MapLocal(candidateDate.Value.At(anchorTime)).TryResolve(ResolveMode);

            if (resolved.HasValue)
            {
               var inst = resolved.Success.ToInstant();

               if (Until.HasValue && inst > Until.Value)
               {
                  yield break;
               }

               if (inst >= startInstant)
               {
                  yield return resolved.Success;
                  yielded++;
               }
            }
            else if (resolved.Error.Code == TimeErrorCode.OutOfRange && candidateDate.Value.Year == TimeConstants.MaxYear)
            {
               yield break;
            }
         }

         if ((long)year + Interval > TimeConstants.MaxYear)
         {
            yield break;
         }

         year += Interval;
      }
   }

   private LocalDate? ResolveMonthlyDate(YearMonth ym, int defaultDay)
   {
      if (ByWeekdayOccurrence.HasValue && ByWeekday != IsoDayOfWeek.None)
      {
         try
         {
            return LocalDate.NthDayOfWeekInMonth(ym.Year, ym.Month, ByWeekday, ByWeekdayOccurrence.Value);
         }
         catch (ArgumentOutOfRangeException)
         {
            return null;
         }
      }

      if (ByMonthDay.HasValue)
      {
         if (ByMonthDay.Value == -1)
         {
            return ym.EndDate;
         }

         var clamped = Math.Min(ByMonthDay.Value, ym.DaysInMonth);
         return new LocalDate(ym.Year, ym.Month, clamped);
      }

      var fallbackDay = Math.Min(defaultDay, ym.DaysInMonth);
      return new LocalDate(ym.Year, ym.Month, fallbackDay);
   }
}
