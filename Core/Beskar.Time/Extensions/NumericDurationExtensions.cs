using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Extensions;

/// <summary>
/// Opt-in fluent numeric duration extensions (for example <c>3.Hours()</c>, <c>15.Minutes()</c>, <c>500.Milliseconds()</c>).
/// </summary>
public static class NumericDurationExtensions
{
   extension(int value)
   {
      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> standard 7-day weeks.</summary>
      public Duration Weeks() => Duration.FromWeeks(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> standard 24-hour days.</summary>
      public Duration Days() => Duration.FromDays(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> hours.</summary>
      public Duration Hours() => Duration.FromHours(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> minutes.</summary>
      public Duration Minutes() => Duration.FromMinutes(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> seconds.</summary>
      public Duration Seconds() => Duration.FromSeconds(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> milliseconds.</summary>
      public Duration Milliseconds() => Duration.FromMilliseconds(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> microseconds.</summary>
      public Duration Microseconds() => Duration.FromMicroseconds(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> nanoseconds.</summary>
      public Duration Nanoseconds() => Duration.FromNanoseconds(value);
   }

   extension(long value)
   {
      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> hours.</summary>
      public Duration Hours() => Duration.FromHours(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> minutes.</summary>
      public Duration Minutes() => Duration.FromMinutes(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> seconds.</summary>
      public Duration Seconds() => Duration.FromSeconds(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> milliseconds.</summary>
      public Duration Milliseconds() => Duration.FromMilliseconds(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> microseconds.</summary>
      public Duration Microseconds() => Duration.FromMicroseconds(value);

      /// <summary>Returns a <see cref="Duration"/> of <paramref name="value"/> nanoseconds.</summary>
      public Duration Nanoseconds() => Duration.FromNanoseconds(value);
   }
}
