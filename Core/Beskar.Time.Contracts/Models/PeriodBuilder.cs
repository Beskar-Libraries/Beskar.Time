namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Mutable fluent builder for constructing immutable <see cref="Period"/> values.
/// </summary>
public sealed class PeriodBuilder
{
   /// <summary>Gets or sets the calendar years component.</summary>
   public int Years { get; set; }

   /// <summary>Gets or sets the calendar months component.</summary>
   public int Months { get; set; }

   /// <summary>Gets or sets the calendar weeks component.</summary>
   public int Weeks { get; set; }

   /// <summary>Gets or sets the calendar days component.</summary>
   public int Days { get; set; }

   /// <summary>Gets or sets the clock hours component.</summary>
   public long Hours { get; set; }

   /// <summary>Gets or sets the clock minutes component.</summary>
   public long Minutes { get; set; }

   /// <summary>Gets or sets the clock seconds component.</summary>
   public long Seconds { get; set; }

   /// <summary>Gets or sets the clock milliseconds component.</summary>
   public long Milliseconds { get; set; }

   /// <summary>Gets or sets the clock microseconds component.</summary>
   public long Microseconds { get; set; }

   /// <summary>Gets or sets the clock nanoseconds component.</summary>
   public long Nanoseconds { get; set; }

   /// <summary>Initializes an empty <see cref="PeriodBuilder"/>.</summary>
   public PeriodBuilder()
   {
   }

   /// <summary>Initializes a <see cref="PeriodBuilder"/> from an existing <see cref="Period"/>.</summary>
   public PeriodBuilder(Period period)
   {
      Years = period.Years;
      Months = period.Months;
      Weeks = period.Weeks;
      Days = period.Days;
      Hours = period.Hours;
      Minutes = period.Minutes;
      Seconds = period.Seconds;
      Milliseconds = period.Milliseconds;
      Microseconds = period.Microseconds;
      Nanoseconds = period.Nanoseconds;
   }

   /// <summary>Builds an immutable <see cref="Period"/> snapshot.</summary>
   public Period Build()
      => new(Years, Months, Weeks, Days, Hours, Minutes, Seconds, Milliseconds, Microseconds, Nanoseconds);
}
