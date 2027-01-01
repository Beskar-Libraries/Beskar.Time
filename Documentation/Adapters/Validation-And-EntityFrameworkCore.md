# Validation & Entity Framework Core

## `Beskar.Time.Validation`

Zero-allocation C# 14 `extension(ref ValidationContext)` helpers built on `Beskar.Validation.Contracts` with structured `TimeValidationErrorCodes`:

| Extension Method | Validates | Error Code(s) |
| :--- | :--- | :--- |
| `ValidateInstantRange` / `ValidateLocalDateRange` / `ValidateLocalDateTimeRange` | Closed `[minInclusive, maxInclusive]` range | `time.out_of_range` |
| `ValidateNotInFuture` / `ValidateNotInPast` | Relative to `IClock` with optional boundary-clamped `allowedSkew` | `time.must_not_be_in_future`, `time.must_not_be_in_past` |
| `ValidateMinimumAge` | Exact completed calendar years at `referenceDate` | `time.minimum_age_not_met` |
| `ValidateBusinessDay` / `ValidateWithinBusinessHours` | Working day or operating hours against any `IBusinessCalendar` | `time.not_a_business_day`, `time.outside_business_hours` |
| `ValidateDuration` | Positive, non-negative, and min/max duration bounds | `time.duration_must_be_positive`, `time.duration_must_be_non_negative`, `time.out_of_range` |
| `ValidateInterval` / `ValidateDateInterval` | Boundedness and min/max span length | `time.interval_must_be_bounded`, `time.interval_length_out_of_range` |
| `ValidateTimeZoneId` | Recognizable IANA/canonical zone (`ReadOnlySpan<char>` or `TimeZoneId`) | `time.invalid_time_zone` |
| `ValidateZonedDateTime` | Expected zone ID and optional instant bounds | `time.zone_mismatch`, `time.out_of_range` |
| `ValidateCronExpression` | Strict 5-field or 6-field Cron grammar | `time.invalid_cron_expression` |
| `ValidatePeriod` | Non-zero and date-only period constraints | `time.invalid_period` |

```csharp
using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;

var ctx = new ValidationContext(options: ValidationOptions.Default);
ctx.ValidateTimeZoneId("ClientTimeZone", request.TimeZone.AsSpan(), timeZoneProvider);
ctx.ValidateMinimumAge("BirthDate", request.BirthDate, minimumYears: 18, referenceDate: today);
ctx.ValidateWithinBusinessHours("AppointmentAt", request.Appointment, BusinessCalendars.GermanyNational);
ctx.ValidateCronExpression("Cron", request.CronExpression.AsSpan());

using var result = ctx.Complete();
```

Inverted bounds (`min > max`) and negative `allowedSkew` / `minimumYears` fail fast with `ArgumentException` / `ArgumentOutOfRangeException`. Oversized invalid strings are sanitized (`"<oversized>"`) before entering validation error payloads.

## `Beskar.Time.EntityFrameworkCore`

Register model-wide EF Core conventions for all 15 `Beskar.Time` value types in one line inside `ConfigureConventions`:

```csharp
using Beskar.Time.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
   protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
   {
      // storeInstantsAsIsoString: false -> Int64 Unix ticks (100ns precision, compact indexable BIGINT)
      // storeInstantsAsIsoString: true  -> fixed 32-char ASCII ISO-8601 string (preserves full nanosecond precision)
      configurationBuilder.UseBeskarTime(storeInstantsAsIsoString: true);
   }
}
```

### Column Mappings & Individual Value Converters

All ASCII ISO/RFC string columns automatically apply `.AreUnicode(false)` and tight `MaxLength` bounds for optimal SQL indexing (`VARCHAR` instead of `NVARCHAR`).

| Type | Default Convention Converter | Alternative Converters |
| :--- | :--- | :--- |
| `Instant` | `InstantUnixTicksValueConverter` (`long`) | `InstantIsoStringValueConverter` (`string`, ns precision), `InstantDateTimeUtcValueConverter` (`DateTime` UTC) |
| `Duration` | `DurationIsoStringValueConverter` (`string`) | `DurationTicksValueConverter` (`long`) |
| `LocalDate` | `LocalDateDateOnlyValueConverter` (`DateOnly`) | - |
| `LocalTime` | `LocalTimeTimeOnlyValueConverter` (`TimeOnly`) | `LocalTimeIsoStringValueConverter` (`string`, ns precision) |
| `LocalDateTime` | `LocalDateTimeDateTimeValueConverter` (`DateTime`) | `LocalDateTimeIsoStringValueConverter` (`string`, ns precision) |
| `UtcOffset` | `UtcOffsetSecondsValueConverter` (`int`) | - |
| `OffsetDateTime` / `OffsetDate` / `OffsetTime` | `OffsetDateTimeStringValueConverter` / `OffsetDateStringValueConverter` / `OffsetTimeStringValueConverter` | - |
| `ZonedDateTime` | `ZonedDateTimeStringValueConverter` (`string`, RFC 9557 IXDTF; supports custom `ITimeZoneProvider` overload) | - |
| `YearMonth` / `AnnualDate` | `YearMonthIntValueConverter` (`int`), `AnnualDateIntValueConverter` (`int`) | - |
| `TimeZoneId` / `Period` / `Interval` / `DateInterval` | ASCII string converters with tight max lengths | - |

`InstantDateTimeUtcValueConverter` normalizes materialized `DateTimeKind.Unspecified` values from SQL providers (such as SQLite or SQL Server `datetime2`) to `DateTimeKind.Utc` before constructing `Instant`, preventing silent `ArgumentException` crashes on read.
