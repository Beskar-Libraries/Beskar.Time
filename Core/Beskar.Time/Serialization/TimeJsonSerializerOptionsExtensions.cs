using System.Text.Json;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Serialization;
using Beskar.Time.TimeZones;

namespace Beskar.Time.Serialization;

/// <summary>
/// Convenience extensions registering all reflection-free <c>Beskar.Time</c> JSON converters on <see cref="JsonSerializerOptions"/>.
/// </summary>
public static class TimeJsonSerializerOptionsExtensions
{
   extension(JsonSerializerOptions options)
   {
      /// <summary>Adds all <c>Beskar.Time</c> JSON converters including <see cref="ZonedDateTimeJsonConverter"/> backed by <paramref name="provider"/>.</summary>
      public JsonSerializerOptions AddBeskarTimeConverters(ITimeZoneProvider? provider = null)
      {
         ArgumentNullException.ThrowIfNull(options);

         var tzProvider = provider ?? DateTimeZoneProviders.Default;

         options.Converters.Add(new InstantJsonConverter());
         options.Converters.Add(new DurationJsonConverter());
         options.Converters.Add(new LocalDateJsonConverter());
         options.Converters.Add(new LocalTimeJsonConverter());
         options.Converters.Add(new LocalDateTimeJsonConverter());
         options.Converters.Add(new UtcOffsetJsonConverter());
         options.Converters.Add(new OffsetDateTimeJsonConverter());
         options.Converters.Add(new OffsetDateJsonConverter());
         options.Converters.Add(new OffsetTimeJsonConverter());
         options.Converters.Add(new YearMonthJsonConverter());
         options.Converters.Add(new AnnualDateJsonConverter());
         options.Converters.Add(new PeriodJsonConverter());
         options.Converters.Add(new IntervalJsonConverter());
         options.Converters.Add(new DateIntervalJsonConverter());
         options.Converters.Add(new TimeZoneIdJsonConverter());
         options.Converters.Add(new ZonedDateTimeJsonConverter(tzProvider));

         return options;
      }
   }
}
