using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Extensions;

/// <summary>
/// C# 14 extension blocks bridging BCL temporal primitives and <see cref="TimeProvider"/> seamlessly with <c>Beskar.Time</c>.
/// </summary>
public static class BclTimeInteropExtensions
{
   extension(DateTimeOffset value)
   {
      /// <summary>Converts this <see cref="DateTimeOffset"/> to a UTC <see cref="Instant"/>.</summary>
      public Instant ToInstant() => Instant.FromDateTimeOffset(value);

      /// <summary>Converts this <see cref="DateTimeOffset"/> to an <see cref="OffsetDateTime"/> preserving offset.</summary>
      public OffsetDateTime ToOffsetDateTime() => OffsetDateTime.FromDateTimeOffset(value);
   }

   extension(DateTime value)
   {
      /// <summary>Converts a UTC <see cref="DateTime"/> to an <see cref="Instant"/> (rejecting non-UTC kinds).</summary>
      public Instant ToInstantUtc() => Instant.FromDateTimeUtc(value);

      /// <summary>Converts a <see cref="DateTime"/> to a wall-clock <see cref="LocalDateTime"/>.</summary>
      public LocalDateTime ToLocalDateTime() => LocalDateTime.FromDateTime(value);
   }

   extension(DateOnly value)
   {
      /// <summary>Converts a <see cref="DateOnly"/> to a <see cref="LocalDate"/>.</summary>
      public LocalDate ToLocalDate() => LocalDate.FromDateOnly(value);
   }

   extension(TimeOnly value)
   {
      /// <summary>Converts a <see cref="TimeOnly"/> to a <see cref="LocalTime"/>.</summary>
      public LocalTime ToLocalTime() => LocalTime.FromTimeOnly(value);
   }

   extension(TimeSpan value)
   {
      /// <summary>Converts a <see cref="TimeSpan"/> to a <see cref="Duration"/>.</summary>
      public Duration ToDuration() => Duration.FromTimeSpan(value);

      /// <summary>Converts a whole-second <see cref="TimeSpan"/> to a <see cref="UtcOffset"/>.</summary>
      public UtcOffset ToUtcOffset() => UtcOffset.FromTimeSpan(value);
   }

   extension(TimeProvider provider)
   {
      /// <summary>Adapts a BCL <see cref="TimeProvider"/> into an <see cref="IClock"/>.</summary>
      public IClock ToBeskarClock() => provider is IClock clock ? clock : new TimeProviderClock(provider);

      /// <summary>Reads the current <see cref="Instant"/> directly from this <see cref="TimeProvider"/>.</summary>
      public Instant GetCurrentInstant()
      {
         ArgumentNullException.ThrowIfNull(provider);
         return Instant.FromDateTimeOffset(provider.GetUtcNow());
      }
   }

   extension(IClock clock)
   {
      /// <summary>Creates a <see cref="ZonedClock"/> viewing <paramref name="clock"/> in UTC.</summary>
      public ZonedClock InUtc() => new(clock, DateTimeZone.Utc);

      /// <summary>Creates a <see cref="ZonedClock"/> viewing <paramref name="clock"/> in <paramref name="zone"/>.</summary>
      public ZonedClock InZone(DateTimeZone zone) => new(clock, zone);

      /// <summary>Adapts this <see cref="IClock"/> into a BCL <see cref="TimeProvider"/>.</summary>
      public TimeProvider ToTimeProvider() => clock is TimeProvider provider ? provider : new ClockTimeProviderAdapter(clock);
   }
}
