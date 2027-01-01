# Beskar.Time Documentation

Reference documentation for `Beskar.Time` core temporal engines and optional Beskar ecosystem adapters.

## Core Guides

- [Primitives, Formatting & NativeAOT JSON](Core/Primitives-And-Formatting.md) - Blittable nanosecond value types (`Instant`, `Duration`, `LocalDate`, `LocalTime`, `LocalDateTime`, `UtcOffset`, `OffsetDateTime`, `ZonedDateTime`, `Period`, `Interval`, `DateInterval`, `YearMonth`, `AnnualDate`, `TimeZoneId`), O(1) civil calendar & Easter math, checked arithmetic, `Result<T, TimeError>` APIs, UTF-8/char span formatting (RFC 3339, RFC 9557, RFC 9110), and NativeAOT JSON converters.
- [Time Zones, DST & Clocks](Core/TimeZones-And-Clocks.md) - `SystemDateTimeZone` O(log N) binary-searched transitions, `SystemTimeZoneProvider` zero-allocation span lookup, `FixedDateTimeZone` / `RuleDateTimeZone`, DST spring-forward gap & fall-back overlap resolution (`TransitionResolveMode`), lock-free timer-refreshed `CoarseClock` (`UseCoarseClock` / `UseCoarseClockFrequency`), custom DI clocks, deterministic `FakeClock`, `ClockDriftMonitor`, and shielded `ITimeObserver` telemetry.
- [Scheduling, Business Calendars & Intervals](Core/Scheduling-Calendars-And-Intervals.md) - `BusinessCalendar` presets (`ISO-Weekdays`, `TARGET2`, `DE-National`, `US-Federal`), custom `HolidayRule` builders, business days & multi-day SLA working hours, DST-safe bitmask `CronSchedule`, calendar-native `RecurrenceRule`, and stack/pooled zero-allocation `IntervalAlgebra`.

## Adapter Guides

- [Validation & Entity Framework Core](Adapters/Validation-And-EntityFrameworkCore.md) - Zero-allocation `Beskar.Validation` helpers (`Beskar.Time.Validation`) and one-line EF Core model conventions & 21 value converters (`Beskar.Time.EntityFrameworkCore`).
- [ASP.NET Core & Audit](Adapters/AspNetCore-And-Audit.md) - Per-request time zone middleware, `IRequestTimeZoneAccessor`, RFC 9110 HTTP date headers (`Beskar.Time.AspNetCore`), and tamper-evident `Beskar.Audit` SHA-256 hash-chained anomaly & clock-drift logging (`Beskar.Time.Audit`).
