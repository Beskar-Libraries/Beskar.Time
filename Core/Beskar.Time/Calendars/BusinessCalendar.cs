using System.Collections.Concurrent;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Calendars;

/// <summary>
/// Immutable, thread-safe business calendar supporting weekend rules, algorithmic holidays, overrides, and DST-safe SLA calculations.
/// </summary>
public sealed class BusinessCalendar : IBusinessCalendar
{
   private const int MaxCachedYears = 256;

   private readonly HolidayRule[] _rules;
   private readonly HashSet<LocalDate> _extraHolidays;
   private readonly HashSet<LocalDate> _workingDayOverrides;
   private readonly ConcurrentDictionary<int, HashSet<LocalDate>> _yearHolidayCache = new();

   /// <inheritdoc />
   public string Name { get; }

   /// <inheritdoc />
   public DayOfWeekMask WeekendDays { get; }

   /// <inheritdoc />
   public BusinessHoursWindow BusinessHours { get; }

   internal BusinessCalendar(
      string name,
      DayOfWeekMask weekendDays,
      BusinessHoursWindow businessHours,
      HolidayRule[] rules,
      HashSet<LocalDate> extraHolidays,
      HashSet<LocalDate> workingDayOverrides)
   {
      Name = name;
      WeekendDays = weekendDays;
      BusinessHours = businessHours;
      _rules = rules;
      _extraHolidays = extraHolidays;
      _workingDayOverrides = workingDayOverrides;
   }

   /// <summary>Creates a new fluent <see cref="BusinessCalendarBuilder"/>.</summary>
   public static BusinessCalendarBuilder CreateBuilder(string name) => new(name);

   /// <inheritdoc />
   public bool IsHoliday(LocalDate date)
   {
      if (_workingDayOverrides.Contains(date))
      {
         return false;
      }

      if (_extraHolidays.Contains(date))
      {
         return true;
      }

      if (_rules.Length == 0)
      {
         return false;
      }

      var yearHolidays = GetYearHolidays(date.Year);
      return yearHolidays.Contains(date);
   }

   /// <inheritdoc />
   public bool IsBusinessDay(LocalDate date)
   {
      if (_workingDayOverrides.Contains(date))
      {
         return true;
      }

      var mask = IsoCalendarMath.ToDayOfWeekMask(date.DayOfWeek);

      if ((WeekendDays & mask) != 0)
      {
         return false;
      }

      return !IsHoliday(date);
   }

   /// <inheritdoc />
   public LocalDate AddBusinessDays(LocalDate date, int businessDays)
   {
      if (businessDays == 0)
      {
         return date;
      }

      var step = businessDays > 0 ? 1 : -1;
      var remaining = Math.Abs(businessDays);
      var cursor = date;

      while (remaining > 0)
      {
         cursor = cursor.PlusDays(step);

         if (IsBusinessDay(cursor))
         {
            remaining--;
         }
      }

      return cursor;
   }

   /// <inheritdoc />
   public int CountBusinessDays(DateInterval interval)
   {
      var count = 0;

      foreach (var date in interval)
      {
         if (IsBusinessDay(date))
         {
            count++;
         }
      }

      return count;
   }

   /// <inheritdoc />
   public LocalDate OnOrAfterBusinessDay(LocalDate date)
   {
      var cursor = date;

      while (!IsBusinessDay(cursor))
      {
         cursor = cursor.PlusDays(1);
      }

      return cursor;
   }

   /// <inheritdoc />
   public LocalDate NextBusinessDay(LocalDate date)
   {
      var cursor = date.PlusDays(1);

      while (!IsBusinessDay(cursor))
      {
         cursor = cursor.PlusDays(1);
      }

      return cursor;
   }

   /// <inheritdoc />
   public LocalDate PreviousBusinessDay(LocalDate date)
   {
      var cursor = date.PlusDays(-1);

      while (!IsBusinessDay(cursor))
      {
         cursor = cursor.PlusDays(-1);
      }

      return cursor;
   }

   /// <inheritdoc />
   public bool IsWithinBusinessHours(ZonedDateTime zonedDateTime)
   {
      if (!IsBusinessDay(zonedDateTime.Date))
      {
         return false;
      }

      var dayMask = IsoCalendarMath.ToDayOfWeekMask(zonedDateTime.DayOfWeek);

      if ((BusinessHours.ActiveDays & dayMask) == 0)
      {
         return false;
      }

      var time = zonedDateTime.TimeOfDay;
      return time >= BusinessHours.OpenTime && time < BusinessHours.CloseTime;
   }

   /// <inheritdoc />
   public ZonedDateTime AddBusinessDuration(ZonedDateTime start, Duration workingDuration)
   {
      if (workingDuration.IsNegative)
      {
         throw new ArgumentOutOfRangeException(nameof(workingDuration), "Working duration must be non-negative.");
      }

      if (workingDuration.IsZero)
      {
         return start;
      }

      var zone = start.Zone;
      var remaining = workingDuration;
      var currentInstant = start.ToInstant();
      var date = start.Date;

      for (var guard = 0; guard < 40_000; guard++)
      {
         var dayMask = IsoCalendarMath.ToDayOfWeekMask(date.DayOfWeek);

         if (IsBusinessDay(date) && (BusinessHours.ActiveDays & dayMask) != 0)
         {
            var openInstant = zone.AtLeniently(date.At(BusinessHours.OpenTime)).ToInstant();
            var closeInstant = zone.AtLeniently(date.At(BusinessHours.CloseTime)).ToInstant();

            if (closeInstant > openInstant)
            {
               if (currentInstant < openInstant)
               {
                  currentInstant = openInstant;
               }

               if (currentInstant < closeInstant)
               {
                  var available = closeInstant - currentInstant;

                  if (remaining <= available)
                  {
                     return currentInstant.Plus(remaining).InZone(zone);
                  }

                  remaining -= available;
               }
            }
         }

         date = date.PlusDays(1);
         currentInstant = zone.AtStartOfDay(date).ToInstant();
      }

      throw new InvalidOperationException("Business duration exceeded maximum calendar search horizon.");
   }

   /// <summary>Returns all resolved observed holidays in <paramref name="year"/> in ascending chronological order.</summary>
   public IReadOnlyList<LocalDate> GetHolidaysInYear(int year)
   {
      if (year < TimeConstants.MinYear || year > TimeConstants.MaxYear)
      {
         throw new ArgumentOutOfRangeException(nameof(year), year, "Year must be between 1 and 9999.");
      }

      var dates = new SortedSet<LocalDate>(GetYearHolidays(year));

      foreach (var extra in _extraHolidays)
      {
         if (extra.Year == year)
         {
            dates.Add(extra);
         }
      }

      foreach (var working in _workingDayOverrides)
      {
         if (working.Year == year)
         {
            dates.Remove(working);
         }
      }

      return [.. dates];
   }

   private HashSet<LocalDate> GetYearHolidays(int year)
   {
      if (_yearHolidayCache.TryGetValue(year, out var cached))
      {
         return cached;
      }

      var computed = ComputeYearHolidays(year);

      if (_yearHolidayCache.Count >= MaxCachedYears)
      {
         return computed;
      }

      return _yearHolidayCache.GetOrAdd(year, computed);
   }

   private HashSet<LocalDate> ComputeYearHolidays(int year)
   {
      var set = new HashSet<LocalDate>();

      for (var i = 0; i < _rules.Length; i++)
      {
         var resolved = _rules[i].ResolveForYear(year);

         if (resolved.HasValue && resolved.Value.Year == year)
         {
            set.Add(resolved.Value);
         }
      }

      if (year > TimeConstants.MinYear)
      {
         for (var i = 0; i < _rules.Length; i++)
         {
            var prev = _rules[i].ResolveForYear(year - 1);

            if (prev.HasValue && prev.Value.Year == year)
            {
               set.Add(prev.Value);
            }
         }
      }

      if (year < TimeConstants.MaxYear)
      {
         for (var i = 0; i < _rules.Length; i++)
         {
            var next = _rules[i].ResolveForYear(year + 1);

            if (next.HasValue && next.Value.Year == year)
            {
               set.Add(next.Value);
            }
         }
      }

      return set;
   }
}
