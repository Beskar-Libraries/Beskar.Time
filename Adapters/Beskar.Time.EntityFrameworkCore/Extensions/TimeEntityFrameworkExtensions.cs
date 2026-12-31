using Beskar.Time.Contracts.Models;
using Beskar.Time.EntityFrameworkCore.Converters;
using Microsoft.EntityFrameworkCore;

namespace Beskar.Time.EntityFrameworkCore.Extensions;

/// <summary>
/// One-line EF Core <see cref="ModelConfigurationBuilder"/> conventions registering value converters for all <c>Beskar.Time</c> types.
/// </summary>
public static class TimeEntityFrameworkExtensions
{
   extension(ModelConfigurationBuilder configurationBuilder)
   {
      /// <summary>
      /// Registers default EF Core property conventions for all <c>Beskar.Time</c> value types.
      /// Set <paramref name="storeInstantsAsIsoString"/> to <see langword="true"/> to preserve sub-100ns nanosecond precision as sortable ASCII ISO-8601 strings instead of 64-bit Unix ticks.
      /// </summary>
      public ModelConfigurationBuilder UseBeskarTime(bool storeInstantsAsIsoString = false)
      {
         ArgumentNullException.ThrowIfNull(configurationBuilder);

         if (storeInstantsAsIsoString)
         {
            configurationBuilder.Properties<Instant>()
               .HaveConversion<InstantIsoStringValueConverter>()
               .AreUnicode(false)
               .HaveMaxLength(32);
         }
         else
         {
            configurationBuilder.Properties<Instant>()
               .HaveConversion<InstantUnixTicksValueConverter>();
         }

         configurationBuilder.Properties<Duration>()
            .HaveConversion<DurationIsoStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(64);

         configurationBuilder.Properties<LocalDate>()
            .HaveConversion<LocalDateDateOnlyValueConverter>();

         configurationBuilder.Properties<LocalTime>()
            .HaveConversion<LocalTimeTimeOnlyValueConverter>();

         configurationBuilder.Properties<LocalDateTime>()
            .HaveConversion<LocalDateTimeDateTimeValueConverter>();

         configurationBuilder.Properties<UtcOffset>()
            .HaveConversion<UtcOffsetSecondsValueConverter>();

         configurationBuilder.Properties<OffsetDateTime>()
            .HaveConversion<OffsetDateTimeStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(48);

         configurationBuilder.Properties<OffsetDate>()
            .HaveConversion<OffsetDateStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(24);

         configurationBuilder.Properties<OffsetTime>()
            .HaveConversion<OffsetTimeStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(32);

         configurationBuilder.Properties<ZonedDateTime>()
            .HaveConversion<ZonedDateTimeStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(200);

         configurationBuilder.Properties<YearMonth>()
            .HaveConversion<YearMonthIntValueConverter>();

         configurationBuilder.Properties<AnnualDate>()
            .HaveConversion<AnnualDateIntValueConverter>();

         configurationBuilder.Properties<TimeZoneId>()
            .HaveConversion<TimeZoneIdStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(TimeZoneId.MaxLength);

         configurationBuilder.Properties<Period>()
            .HaveConversion<PeriodStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(128);

         configurationBuilder.Properties<Interval>()
            .HaveConversion<IntervalStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(96);

         configurationBuilder.Properties<DateInterval>()
            .HaveConversion<DateIntervalStringValueConverter>()
            .AreUnicode(false)
            .HaveMaxLength(24);

         return configurationBuilder;
      }
   }
}
