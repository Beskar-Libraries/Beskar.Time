<p align="center">
   <img src="https://raw.githubusercontent.com/Beskar-Libraries/Beskar.Time/master/Resources/banner.png" alt="Beskar.Time" width="100%" />
</p>
<p align="center">
   Span-first, nanosecond-precision temporal library for <code>.NET 11</code>.<br/>
   Blittable <code>Instant</code>, <code>Duration</code>, <code>LocalDate</code>, and <code>ZonedDateTime</code> primitives, O(log N) IANA DST transitions, lock-free timer-refreshed <code>CoarseClock</code>, business calendars &amp; SLAs, DST-safe Cron/recurrence, pooled interval algebra, and optional Beskar adapters.<br/>
   Zero reflection and NativeAOT-ready from ultra-low-latency telemetry hot paths to globally distributed services.<br/><br/>
   <a href="#about">About</a>
   ·
   <a href="#nuget-packages-overview">NuGet Packages</a>
   ·
   <a href="#quick-start">Quick Start</a>
   ·
   <a href="#real-world-use-case-examples">Use Cases</a>
   ·
   <a href="#security--nativeaot">Security &amp; NativeAOT</a>
   ·
   <a href="#examples">Examples</a>
   ·
   <a href="#documentation">Documentation</a>
   ·
   <a href="#performance-benchmarks">Performance</a>
</p>
<br/>

---
<br/>

![.NET 11](https://img.shields.io/badge/.NET-11.0-blueviolet)
![Code Poetry](https://img.shields.io/badge/code-is_poetry-orange)
![Issues](https://img.shields.io/github/issues/Beskar-Libraries/Beskar.Time)
![Repo Size](https://img.shields.io/github/repo-size/Beskar-Libraries/Beskar.Time.svg)
[![License: MITNC-1.1](https://img.shields.io/badge/License-MITNC--1.1-red.svg)](https://github.com/Beskar-Libraries/Beskar.Time/blob/master/LICENSE.md)

## About

- Built for **.NET 11**, NativeAOT-ready, and reflection-free on clock reads, nanosecond arithmetic, O(1) Gregorian civil calendar decomposition, O(log N) DST transition lookup, UTF-8 wire formatting/parsing, interval coalescing, and JSON serialization hot paths.
- **Explicit temporal type safety**: Separates `Instant` (16-byte `Int128` UTC nanoseconds), `Duration`, `LocalDate`, `LocalTime`, `LocalDateTime`, `UtcOffset`, `OffsetDateTime`, `ZonedDateTime`, `Period`, `Interval`, `DateInterval`, `YearMonth`, `AnnualDate`, and `TimeZoneId` so ambiguous wall-clock vs. UTC bugs fail at compile time.
- **Measured span-first hot paths**: `0.94 ns` (`0 B`) `CoarseClock` Unix ticks / `1.38 ns` (`0 B`) `Instant` (**15-22x faster** than `DateTimeOffset.UtcNow`), `1.65 ns` (`0 B`) checked nanosecond addition, `5.90 ns` (`0 B`) `LocalDate` decomposition, `11.41 ns` (`0 B`) `SystemDateTimeZone.GetUtcOffset` (**38% faster** than BCL `TimeZoneInfo`), `16.29 ns` (`0 B`) RFC 9110 HTTP date parsing, `21.25 ns` (`0 B`) span zone lookup, `68.03 ns` (`0 B`) 8-interval algebra, and `81.34 ns` (`0 B`) NativeAOT RFC 9557 JSON serialization.
- **Lock-free timer-refreshed `CoarseClock` & pluggable DI clocks**: Configure `UseCoarseClockFrequency(100)`, `UseCoarseClock(interval)`, or custom `UseClock(...)` / `UseClock<TClock>()` in one line; pairs directly with deterministic `FakeClock` for zero-sleep tests.
- **Business calendars, DST-safe Cron, recurrence & interval algebra**: Built-in `ISO-Weekdays`, `TARGET2`, `DE-National`, and `US-Federal` holiday calendars with multi-day SLA working-hours math, bitmask 5/6-field Cron, calendar-native `RecurrenceRule`, and stack/pooled `IntervalAlgebra`.
- **Native Beskar ecosystem adapters**: Optional packages for `Beskar.Validation` (zero-allocation edge validation), Entity Framework Core (one-line `UseBeskarTime()` + 21 converters), ASP.NET Core (per-request time zone middleware & RFC 9110 headers), and `Beskar.Audit` (SHA-256 hash-chained anomaly & clock-drift logging).

---

## NuGet Packages Overview

| Package / Project | Description | NuGet Link |
| :--- | :--- | :--- |
| **Beskar.Time** | Core engine: O(log N) `SystemDateTimeZone`, `SystemTimeZoneProvider`, lock-free `CoarseClock`, `FakeClock`, `ClockDriftMonitor`, `BusinessCalendar` + SLA calculator, DST-safe `CronSchedule`, `RecurrenceRule`, pooled `IntervalAlgebra`, RFC 9557 & RFC 9110 formatters, DI extensions, and NativeAOT `TimeJsonSerializerContext`. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Time.svg)](https://www.nuget.org/packages/Beskar.Time/) |
| **Beskar.Time.Contracts** | Lightweight zero-reflection contracts: blittable nanosecond `Instant`, `Duration`, `LocalDate`, `LocalTime`, `LocalDateTime`, `UtcOffset`, `OffsetDateTime`, `ZonedDateTime`, `Period`, `Interval`, `DateInterval`, `YearMonth`, `AnnualDate`, `TimeZoneId`, `[FastEnum]` enums, `IsoCalendarMath`, 15 UTF-8 JSON converters, and interfaces. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Time.Contracts.svg)](https://www.nuget.org/packages/Beskar.Time.Contracts/) |
| **Beskar.Time.Validation** | Zero-allocation `Beskar.Validation` extensions for instant/date/duration/interval bounds, clock-relative skew checks, minimum age, business days & operating hours, IANA time zone IDs, and Cron expressions. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Time.Validation.svg)](https://www.nuget.org/packages/Beskar.Time.Validation/) |
| **Beskar.Time.EntityFrameworkCore** | One-line `UseBeskarTime()` conventions (ASCII `AreUnicode(false)` columns) and 21 value converters covering all temporal primitives, including nanosecond-preserving ISO strings, Unix ticks, `DateTime` UTC, and RFC 9557 `ZonedDateTime`. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Time.EntityFrameworkCore.svg)](https://www.nuget.org/packages/Beskar.Time.EntityFrameworkCore/) |
| **Beskar.Time.AspNetCore** | Per-request time zone resolution middleware (`X-Time-Zone` / query param), scoped `IRequestTimeZoneAccessor`, automatic Minimal API / MVC JSON converters, and zero-allocation RFC 9110 HTTP date header extensions. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Time.AspNetCore.svg)](https://www.nuget.org/packages/Beskar.Time.AspNetCore/) |
| **Beskar.Time.Audit** | `BeskarAuditTimeObserver` forwarding DST rejections, unknown time zones, invalid request headers, and NTP clock-drift alerts into `Beskar.Audit` SHA-256 hash chains with control/bidi sanitization and a `1.40 ns / 0 B` skipped-Info fast path. | [![NuGet Version](https://img.shields.io/nuget/v/Beskar.Time.Audit.svg)](https://www.nuget.org/packages/Beskar.Time.Audit/) |

---

## Quick Start

```powershell
dotnet add package Beskar.Time
```

### 1. Instants, Time Zones & Explicit DST Resolution

```csharp
using System.Globalization;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.TimeZones;

var nowUtc = Instant.FromUtc(2026, 12, 31, 17, 41, 34, millisecond: 123, microsecond: 456, nanosecond: 789);
var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
var tokyo = DateTimeZoneProviders.System.GetZone("Asia/Tokyo");

var inBerlin = nowUtc.InZone(berlin);   // 2026-12-31T18:41:34.123456789+01:00[Europe/Berlin]
var inTokyo = inBerlin.WithZone(tokyo); // 2027-01-01T02:41:34.123456789+09:00[Asia/Tokyo]

// Explicit spring-forward DST gap handling (Europe/Berlin jumps 02:00 -> 03:00 on 2026-03-29)
var mapping = berlin.MapLocal(new LocalDateTime(2026, 3, 29, 2, 30, 0));
var strict = mapping.TryResolve(TransitionResolveMode.Strict);   // Failed: SkippedLocalTime
var lenient = mapping.Resolve(TransitionResolveMode.Lenient);    // 2026-03-29T03:00:00+02:00[Europe/Berlin]
Console.WriteLine(lenient.ToString("G", CultureInfo.InvariantCulture));
```

### 2. High-Throughput `CoarseClock` & Custom DI Clock Configuration

```csharp
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

// Refresh cached UTC ticks 100 times/sec (every 10 ms) on a background timer; hot reads take ~1 ns & 0 B
services.AddBeskarTime(o => o.DefaultTimeZoneId = "Europe/Berlin")
   .UseCoarseClockFrequency(updatesPerSecond: 100);

// Or plug in any custom IClock implementation, instance, or factory:
// services.AddBeskarTime().UseCoarseClock(25.Milliseconds());
// services.AddBeskarTime().UseClock<MyCustomClock>();
// services.AddBeskarTime().UseClock(sp => new MyCustomClock(sp.GetRequiredService<TimeProvider>()));

await using var provider = services.BuildServiceProvider();
var clock = provider.GetRequiredService<IClock>();
var now = clock.GetCurrentInstant();
```

### 3. Business Calendars, Public Holidays & Multi-Day SLA

```csharp
using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.TimeZones;

var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
var deCal = BusinessCalendars.GermanyNational; // 08:00-17:00 Mon-Fri + German statutory holidays

// Skips Good Friday (2026-04-03), weekend, and Easter Monday (2026-04-06) -> Tuesday 2026-04-07
var nextBusinessDay = deCal.AddBusinessDays(new LocalDate(2026, 4, 2), 1);

// 6h SLA from Thu 15:00 -> uses 2h on Thu (15:00-17:00), resumes Tue 08:00 -> Tue 2026-04-07T12:00+02:00
var slaStart = new LocalDateTime(2026, 4, 2, 15, 0).InZoneStrictly(berlin);
var slaDeadline = deCal.AddBusinessDuration(slaStart, 6.Hours());
```

---

## Real-World Use-Case Examples

### 1. High-Throughput Telemetry & Rate Limiting with `CoarseClock`

Avoid OS clock syscalls in hot loops (caches, rate limiters, metrics, expiry sweeps) while keeping deterministic `FakeClock` testing via `TimeProvider`.

```csharp
using Beskar.Time.Clocks;
using Beskar.Time.Extensions;

// Zero-allocation process-wide 100 Hz coarse clock
var unixTicks = CoarseClock.Shared.CurrentUnixTimeTicks; // ~0.94 ns, 0 B
var instant = CoarseClock.Shared.GetCurrentInstant();    // ~1.38 ns, 0 B

// Deterministic unit test: FakeClock drives CoarseClock timers with zero Thread.Sleep
var fake = FakeClock.FromUtc(2026, 12, 31, 12, 0, 0);
using var coarse = CoarseClock.CreateWithFrequency(updatesPerSecond: 100, backingClock: fake, timerProvider: fake);

fake.Advance(4.Milliseconds()); // Still cached at 12:00:00.000
fake.Advance(6.Milliseconds()); // Timer fires at +10ms -> refreshes to 12:00:00.010
```

### 2. DST-Safe Cron Jobs & Monthly End-of-Month Billing Recurrence

Schedule recurring background jobs and monthly invoices without skipping spring-forward DST gaps, firing twice on fall-back overlaps, or drifting from the 31st to the 28th.

```csharp
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;

var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");

// 02:30 daily job survives spring-forward gap cleanly via Lenient resolution
var cron = CronSchedule.Parse("30 2 * * *");
var beforeDst = new LocalDateTime(2026, 3, 28, 12, 0).InZoneStrictly(berlin);
var nextTrigger = cron.GetNextOccurrence(beforeDst, TransitionResolveMode.Lenient);

// Always fires on the last calendar day of each month (Jan 31, Feb 28, Mar 31, Apr 30)
var monthEndRule = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
   .OnDayOfMonth(-1)
   .Take(4)
   .Build();

var anchor = new LocalDateTime(2026, 1, 31, 18, 0).InZoneStrictly(berlin);
var billingDates = monthEndRule.EnumerateOccurrences(anchor).ToArray();
```

### 3. Booking Availability & Maintenance Blackouts with `IntervalAlgebra`

Coalesce overlapping blackout windows and compute net open availability with stack buffers (`<= 32` intervals) or pooled `SpanOwner<Interval>` memory.

```csharp
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;

var serviceWindow = Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 8, 0), 10.Hours());
ReadOnlySpan<Interval> blackouts =
[
   Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 12, 0), 1.Hours()),
   Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 12, 30), 1.Hours())
];

var availableSlices = IntervalAlgebra.Subtract(serviceWindow, blackouts); // [08:00..12:00), [13:30..18:00)
var totalAvailable = IntervalAlgebra.TotalCoveredDuration(availableSlices); // PT8H30M (0 B)
```

### 4. API Edge Validation, Per-Request Time Zones & Audit Compliance

Validate temporal inputs with zero-allocation `Beskar.Time.Validation`, resolve client time zones automatically in ASP.NET Core, detect NTP wall-clock jumps with `ClockDriftMonitor`, and stream anomalies into `Beskar.Audit`.

```csharp
using Beskar.Audit.DependencyInjection;
using Beskar.Time.AspNetCore;
using Beskar.Time.Audit;
using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;

services.AddBeskarAudit().AddSink(auditSink);
services.AddBeskarTime(o => o.DefaultTimeZoneId = "Europe/Berlin")
   .UseBeskarAudit(recordInfoEvents: false)
   .AddAspNetCore(o =>
   {
      o.HeaderName = "X-Time-Zone";
      o.DefaultTimeZoneId = "UTC";
   });

// Zero-allocation edge validation on API inputs
var ctx = new ValidationContext(options: ValidationOptions.Default);
ctx.ValidateTimeZoneId("ClientTimeZone", "Europe/Berlin".AsSpan(), tzProvider);
ctx.ValidateMinimumAge("BirthDate", new LocalDate(2005, 5, 1), minimumYears: 18, referenceDate: new LocalDate(2026, 12, 31));
ctx.ValidateWithinBusinessHours("SupportTicketAt", slaStart, BusinessCalendars.GermanyNational);
ctx.ValidateCronExpression("Cron", "0 9 * * MON-FRI".AsSpan());

using var validation = ctx.Complete();
```

### 5. NativeAOT RFC 9557 JSON, RFC 9110 HTTP Dates & EF Core Persistence

Serialize nanosecond `Instant` and `ZonedDateTime` values without reflection, write RFC 9110 caching headers directly to UTF-8 spans, and persist all 15 temporal types in EF Core with one convention call.

```csharp
using System.Text.Json;
using Beskar.Time.Contracts.Models;
using Beskar.Time.EntityFrameworkCore.Extensions;
using Beskar.Time.Formatting;
using Beskar.Time.Serialization;
using Microsoft.EntityFrameworkCore;

// NativeAOT JSON (RFC 9557 IXDTF): "2026-12-31T18:41:34.123456789+01:00[Europe/Berlin]"
var json = JsonSerializer.Serialize(inBerlin, TimeJsonSerializerContext.Default.ZonedDateTime);
var roundtripped = JsonSerializer.Deserialize(json, TimeJsonSerializerContext.Default.ZonedDateTime);

// Zero-allocation RFC 9110 IMF-fixdate ("Thu, 31 Dec 2026 17:41:34 GMT")
Span<byte> httpDate = stackalloc byte[HttpDateFormat.ImfFixdateLength];
HttpDateFormat.TryFormat(nowUtc, httpDate, out _);

// EF Core ConfigureConventions (15 types, ASCII VARCHAR columns, optional nanosecond ISO strings)
// configurationBuilder.UseBeskarTime(storeInstantsAsIsoString: true);
```

---

## Security & NativeAOT

- **Fail-closed temporal invariants**: Checked nanosecond arithmetic, strict RFC 9557 offset/zone cross-checking (`ZoneMismatch`), bounded 256-year transition and holiday caches, `9999-12-31` termination guards in Cron and recurrence loops, and non-disposable `CoarseClock.Shared` protection prevent silent corruption and resource exhaustion.
- **Hardened observability & edge parsing**: `Beskar.Time.AspNetCore` and `Beskar.Time.Audit` sanitize control, line-separator, bidirectional override, and unpaired surrogate characters in headers and audit fields, shield observer callbacks from breaking business flows, and grant a bounded 5-second post-cancellation grace timeout for durability-critical audit writes.
- **Full trim & NativeAOT compatibility**: Every shippable package sets `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`, ships source-generated `TimeJsonSerializerContext` and `[FastEnum]` code generation, and runs zero reflection on hot paths.

---

## Examples

Run the end-to-end walkthrough (blittable primitives, DST transitions, Easter & SLA business calendar, Cron/recurrence/interval algebra, 100 Hz `CoarseClock` via DI, Validation + ASP.NET Core + `Beskar.Audit`, and SQLite EF Core persistence):

```powershell
dotnet run --project Examples/Beskar.Time.Example -c Release
```

---

## Documentation

| Guide | Topics Covered |
| :--- | :--- |
| [Documentation Index](Documentation/README.md) | Overview and navigation for all core and adapter guides |
| [Primitives, Formatting & NativeAOT JSON](Documentation/Core/Primitives-And-Formatting.md) | Blittable value types, checked math, O(1) civil/Easter calendar, UTF-8 RFC 3339/9557/9110, NativeAOT JSON |
| [Time Zones, DST & Clocks](Documentation/Core/TimeZones-And-Clocks.md) | O(log N) transitions, span zone lookup, DST resolution, `CoarseClock` & DI clocks, `FakeClock`, `ClockDriftMonitor` |
| [Scheduling, Business Calendars & Intervals](Documentation/Core/Scheduling-Calendars-And-Intervals.md) | Built-in/custom holiday calendars, SLA working hours, DST-safe Cron, `RecurrenceRule`, `IntervalAlgebra` |
| [Validation & Entity Framework Core](Documentation/Adapters/Validation-And-EntityFrameworkCore.md) | `Beskar.Time.Validation` helpers and `Beskar.Time.EntityFrameworkCore` conventions & 21 converters |
| [ASP.NET Core & Audit](Documentation/Adapters/AspNetCore-And-Audit.md) | Per-request time zone middleware, RFC 9110 HTTP date headers, and `Beskar.Audit` hash-chained logging |

---

## Performance Benchmarks

Measured with BenchmarkDotNet `v0.16.0-preview.2` on Windows 11, AMD Ryzen 9 9950X3D2 4.29GHz, `.NET 11.0.0` (X64 RyuJIT x86-64-v4), `ShortRun` (`[MemoryDiagnoser]`):

```powershell
dotnet run --project Benchmarks/Beskar.Time.Benchmarks -c Release -- --job short --filter "*"
```

### Core Hot Paths (`TimeCoreBenchmarks`)

| Method | Mean | Ratio | Allocated |
| :--- | ---: | ---: | ---: |
| `BclDateTimeOffsetUtcNow` *(Baseline)* | 20.68 ns | 1.00x | 0 B |
| `SystemClockGetCurrentInstant` | 23.42 ns | 1.13x | 0 B |
| `CoarseClockGetCurrentInstant` | **1.38 ns** | **0.07x** | **0 B** |
| `CoarseClockCurrentUnixTimeTicks` | **0.94 ns** | **0.05x** | **0 B** |
| `InstantPlusDuration` | 1.65 ns | 0.08x | 0 B |
| `LocalDateDeconstruct` | 5.90 ns | 0.29x | 0 B |
| `LocalDatePlusMonths` | 12.51 ns | 0.61x | 0 B |
| `InstantTryFormatUtf8` | 23.33 ns | 1.13x | 0 B |
| `InstantTryParseUtf8` | 22.20 ns | 1.07x | 0 B |
| `HttpDateTryFormatUtf8` | 16.35 ns | 0.79x | 0 B |
| `HttpDateTryParseUtf8` | 16.29 ns | 0.79x | 0 B |
| `ZonedDateTimeTryParseRfc9557Utf8` | 86.47 ns | 4.18x | 0 B |
| `ZonedDateTimeJsonSerializeAot` | 81.34 ns | 3.93x | 0 B |
| `ZonedDateTimeJsonDeserializeAot` | 150.46 ns | 7.28x | 128 B |

### Engine & Adapters (`TimeEngineAndAdapterBenchmarks`)

| Method | Mean | Ratio | Allocated |
| :--- | ---: | ---: | ---: |
| `BclTimeZoneInfoGetUtcOffset` *(Baseline)* | 18.31 ns | 1.00x | 0 B |
| `SystemDateTimeZoneGetUtcOffset` | **11.41 ns** | **0.62x** | **0 B** |
| `SystemDateTimeZoneMapLocalDstGap` | 35.96 ns | 1.97x | 64 B |
| `SystemTimeZoneProviderTryGetZoneSpan` | 21.25 ns | 1.16x | 0 B |
| `CronGetNextOccurrence` | 149.73 ns | 8.18x | 128 B |
| `BusinessCalendarAddBusinessDays5` | 75.79 ns | 4.14x | 0 B |
| `BusinessCalendarAddBusinessDuration6h` | 274.91 ns | 15.02x | 576 B |
| `IntervalAlgebraTotalCoveredDuration8` | 68.03 ns | 3.72x | 0 B |
| `ValidationAdapterValidHotPath` | 114.66 ns | 6.27x | 112 B |
| `EfCoreInstantIsoConverterRoundtrip` | 52.87 ns | 2.89x | 88 B |
| `AuditObserverFilteredInfoFastPath` | **1.40 ns** | **0.08x** | **0 B** |

---

## License

Beskar.Time is free, source-available software licensed under the [MIT + No Capture License (MITNC-1.1)](https://github.com/Beskar-Libraries/Beskar.Time/blob/master/LICENSE.md).

Disclaimer: Beskar.Time is an independent, free, source-available software project and is not affiliated with, endorsed by, or sponsored by The Walt Disney Company or Lucasfilm Ltd.
