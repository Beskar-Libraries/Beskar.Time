using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Scheduling;

/// <summary>
/// Fluent builder for constructing immutable <see cref="RecurrenceRule"/> schedules.
/// </summary>
public sealed class RecurrenceRuleBuilder
{
   private readonly RecurrenceFrequency _frequency;
   private int _interval = 1;
   private DayOfWeekMask _byDay = DayOfWeekMask.None;
   private int? _byMonthDay;
   private int? _byWeekdayOccurrence;
   private IsoDayOfWeek _byWeekday = IsoDayOfWeek.None;
   private int? _maxCount;
   private Instant? _until;
   private TransitionResolveMode _resolveMode = TransitionResolveMode.Lenient;

   /// <summary>Initializes a new <see cref="RecurrenceRuleBuilder"/>.</summary>
   public RecurrenceRuleBuilder(RecurrenceFrequency frequency)
   {
      if (frequency is < RecurrenceFrequency.Minutely or > RecurrenceFrequency.Yearly)
      {
         throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unknown RecurrenceFrequency.");
      }

      _frequency = frequency;
   }

   /// <summary>Sets the positive step interval (for example every 2 weeks).</summary>
   public RecurrenceRuleBuilder Every(int interval)
   {
      if (interval < 1)
      {
         throw new ArgumentOutOfRangeException(nameof(interval), "Interval must be at least 1.");
      }

      _interval = interval;
      return this;
   }

   /// <summary>Restricts occurrences to matching days of the week.</summary>
   public RecurrenceRuleBuilder OnDays(DayOfWeekMask days)
   {
      if ((days & ~DayOfWeekMask.All) != 0)
      {
         throw new ArgumentOutOfRangeException(nameof(days), days, "ByDay contains unrecognized day-of-week flags.");
      }

      _byDay = days;
      return this;
   }

   /// <summary>Sets a target day of the month (1..31, or -1 for the last day of each month).</summary>
   public RecurrenceRuleBuilder OnDayOfMonth(int dayOfMonth)
   {
      if (dayOfMonth != -1 && (dayOfMonth < 1 || dayOfMonth > 31))
      {
         throw new ArgumentOutOfRangeException(nameof(dayOfMonth), "Day of month must be 1..31 or -1.");
      }

      _byMonthDay = dayOfMonth;
      _byWeekdayOccurrence = null;
      _byWeekday = IsoDayOfWeek.None;
      return this;
   }

   /// <summary>Targets the Nth weekday of the month (for example 2nd Tuesday or -1 for last Friday).</summary>
   public RecurrenceRuleBuilder OnNthWeekdayOfMonth(int occurrence, IsoDayOfWeek dayOfWeek)
   {
      if (occurrence == 0 || occurrence < -5 || occurrence > 5)
      {
         throw new ArgumentOutOfRangeException(nameof(occurrence));
      }

      if (dayOfWeek is < IsoDayOfWeek.Monday or > IsoDayOfWeek.Sunday)
      {
         throw new ArgumentOutOfRangeException(nameof(dayOfWeek));
      }

      _byWeekdayOccurrence = occurrence;
      _byWeekday = dayOfWeek;
      _byMonthDay = null;
      return this;
   }

   /// <summary>Limits total emitted occurrences to <paramref name="maxCount"/>.</summary>
   public RecurrenceRuleBuilder Take(int maxCount)
   {
      if (maxCount < 1)
      {
         throw new ArgumentOutOfRangeException(nameof(maxCount));
      }

      _maxCount = maxCount;
      return this;
   }

   /// <summary>Stops emitting occurrences after <paramref name="until"/> (inclusive).</summary>
   public RecurrenceRuleBuilder Until(Instant until)
   {
      _until = until;
      return this;
   }

   /// <summary>Configures how DST skipped and ambiguous wall-clock times are resolved.</summary>
   public RecurrenceRuleBuilder WithResolveMode(TransitionResolveMode resolveMode)
   {
      if (resolveMode is < TransitionResolveMode.Strict or > TransitionResolveMode.ReturnEndOfIntervalBefore)
      {
         throw new ArgumentOutOfRangeException(nameof(resolveMode), resolveMode, "Unknown TransitionResolveMode.");
      }

      _resolveMode = resolveMode;
      return this;
   }

   /// <summary>Builds the immutable <see cref="RecurrenceRule"/>.</summary>
   public RecurrenceRule Build()
      => new(
         _frequency,
         _interval,
         _byDay,
         _byMonthDay,
         _byWeekdayOccurrence,
         _byWeekday,
         _maxCount,
         _until,
         _resolveMode);
}
