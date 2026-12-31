using System.Text.Json.Serialization;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Serialization;

/// <summary>
/// Source-generated NativeAOT <see cref="JsonSerializerContext"/> covering all <c>Beskar.Time</c> temporal value types.
/// </summary>
[JsonSourceGenerationOptions(
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
   Converters = [typeof(ZonedDateTimeJsonConverter)])]
[JsonSerializable(typeof(Instant))]
[JsonSerializable(typeof(Duration))]
[JsonSerializable(typeof(LocalDate))]
[JsonSerializable(typeof(LocalTime))]
[JsonSerializable(typeof(LocalDateTime))]
[JsonSerializable(typeof(UtcOffset))]
[JsonSerializable(typeof(OffsetDateTime))]
[JsonSerializable(typeof(OffsetDate))]
[JsonSerializable(typeof(OffsetTime))]
[JsonSerializable(typeof(YearMonth))]
[JsonSerializable(typeof(AnnualDate))]
[JsonSerializable(typeof(Period))]
[JsonSerializable(typeof(Interval))]
[JsonSerializable(typeof(DateInterval))]
[JsonSerializable(typeof(TimeZoneId))]
[JsonSerializable(typeof(ZonedDateTime))]
public sealed partial class TimeJsonSerializerContext : JsonSerializerContext;
