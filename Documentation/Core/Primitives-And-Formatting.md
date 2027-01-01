# Primitives, Formatting & NativeAOT JSON

## Blittable Nanosecond Value Types

`Beskar.Time.Contracts` separates timeline instants, wall-clock calendar values, fixed UTC offsets, and IANA-anchored zoned timestamps into dedicated `readonly struct` types so ambiguous date/time misuse is prevented at compile time.

| Type | Internal Representation | Struct Size | Primary Use Case |
| :--- | :--- | ---: | :--- |
| `Instant` | `int` days since `1970-01-01` + `long` nano-of-day (`Int128` Unix ns API) | 16 bytes | Global UTC timestamps, event logs, distributed locks, persistence |
| `Duration` | `int` floor days + `long` nano-of-day (`Int128` total ns API) | 16 bytes | Exact elapsed time, TTLs, clock drift, SLA budgets, timeouts |
| `LocalDate` | `int` days since `0001-01-01` (`DateOnly.DayNumber`) | 4 bytes | Birthdays, billing dates, settlement dates, holiday schedules |
| `LocalTime` | `long` nanoseconds since midnight (`0..86_399_999_999_999`) | 8 bytes | Business hours, daily cutoffs, alarm times |
| `LocalDateTime` | `LocalDate` + `LocalTime` | 16 bytes | Unzoned wall-clock date/time before `DateTimeZone.MapLocal` |
| `UtcOffset` | `int` signed seconds (`-18:00..+18:00`) | 4 bytes | Fixed UTC offsets without DST rules |
| `OffsetDateTime` | `LocalTime` + `LocalDate` + `UtcOffset` (zero-padding) | 16 bytes | RFC 3339 wire payloads preserving sender offset |
| `OffsetDate` / `OffsetTime` | `LocalDate` or `LocalTime` + `UtcOffset` | 8 / 16 bytes | Offset-qualified dates and times |
| `ZonedDateTime` | `OffsetDateTime` + `DateTimeZone` | 24 bytes | Local date/time anchored to a real IANA time zone with DST rules |
| `Period` | `Years, Months, Weeks, Days` (`int`) + `Hours..Nanoseconds` (`long`) | 64 bytes | Calendar-aware deltas (`P1M`, `P2Y6M`, `PT15M`) |
| `Interval` | `Instant` start/end + presence flags (half-open `[Start, End)`) | 40 bytes | Maintenance windows, bookings, blackout slices, lease windows |
| `DateInterval` | `LocalDate Start`, `LocalDate End` (inclusive `[Start, End]`) | 8 bytes | Freeze periods, billing cycles, date ranges (zero-alloc enumerator) |
| `YearMonth` / `AnnualDate` | Packed `int` / packed `byte` month & day | 4 / 2 bytes | Billing months (`2026-12`), recurring annual dates (`--12-31`) |
| `TimeZoneId` | Validated canonical `string` wrapper | 8 bytes | Type-safe IANA/canonical zone identifiers in entities and DTOs |

### Constructing Values & Checked Arithmetic

```csharp
using System.Globalization;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;

var now = Instant.FromUtc(2026, 12, 31, 17, 41, 34, millisecond: 123, microsecond: 456, nanosecond: 789);
var deadline = now + 2.Hours() + 15.Minutes();

// Non-throwing Result<T, TimeError> APIs for untrusted or boundary inputs
var safeAdd = Instant.MaxValue.TryPlus(1.Seconds());
if (safeAdd.Failed)
{
   Console.WriteLine($"{safeAdd.Error.Code.ToFastString()}: {safeAdd.Error.Message}");
}

// End-of-month clamping and exact age computation
var jan31 = new LocalDate(2026, 1, 31);
var feb28 = jan31.PlusMonths(1); // 2026-02-28
var age = new LocalDate(2000, 2, 29).AgeAt(new LocalDate(2026, 2, 28)); // 25
```

All operators (`+`, `-`, `*`, `/`) run with checked bounds so overflow never wraps silently. `Duration.TotalTicks` and `Duration.TotalMicroseconds` also check `Int64` overflow explicitly on extreme `Int128` values.

### O(1) Civil Calendar & Easter Math

`IsoCalendarMath` uses closed-form proleptic Gregorian arithmetic (`O(1)` days-to-civil and civil-to-days conversions, zero loops) across years `0001..9999`, ISO-8601 week numbering (`IsoWeekYear` / `IsoWeekOfYear`), and Meeus/Jones/Butcher Gregorian Easter calculation (`LocalDate.EasterSunday(int year)`).

```csharp
var easter2026 = LocalDate.EasterSunday(2026); // 2026-04-05 (Sunday)
var isoWeek = $"{easter2026.IsoWeekYear}-W{easter2026.IsoWeekOfYear:D2}"; // 2026-W14
```

## Span & UTF-8 Formatting and Parsing

All value types implement `ISpanFormattable`, `IUtf8SpanFormattable`, `ISpanParsable<T>`, and `IUtf8SpanParsable<T>`, plus `TryParseResult` returning `Result<T, TimeError>`.

| Standard | API | Example Wire Value | Allocation |
| :--- | :--- | :--- | ---: |
| RFC 3339 / ISO 8601 | `Instant.TryFormat` / `Instant.TryParse` | `2026-12-31T17:41:34.123456789Z` | 0 B |
| RFC 9557 IXDTF | `ZonedDateTime.TryFormat` / `ZonedDateTimeFormat.TryParse` | `2026-12-31T18:41:34.123456789+01:00[Europe/Berlin]` | 0 B |
| RFC 9110 IMF-fixdate | `HttpDateFormat.TryFormat` / `TryParse` | `Thu, 31 Dec 2026 17:41:34 GMT` | 0 B |
| ISO 8601 Duration / Period | `Duration.TryFormat`, `Period.TryFormat` | `PT2H15M30S`, `P2Y6M` | 0 B |

```csharp
using System.Globalization;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Formatting;

Span<byte> utf8 = stackalloc byte[40];
if (now.TryFormat(utf8, out var written, "G".AsSpan(), CultureInfo.InvariantCulture))
{
   Instant.TryParse(utf8[..written], CultureInfo.InvariantCulture, out var parsed);
}

// Strict RFC 9110 IMF-fixdate UTF-8 formatting (packed byte lookup tables, 0 B)
Span<byte> httpBytes = stackalloc byte[HttpDateFormat.ImfFixdateLength];
HttpDateFormat.TryFormat(now, httpBytes, out _);
```

- `Instant` format specifiers: `"G"` trims trailing fractional zeros; `"O"` always emits fixed 9-digit nanoseconds (`yyyy-MM-ddTHH:mm:ss.fffffffffZ`) for lexicographical sorting.
- `ZonedDateTimeFormat.TryParse` validates both the explicit offset and the bracketed IANA zone identifier, rejecting mismatched offset/zone pairs with `TimeErrorCode.ZoneMismatch` instead of silently trusting one over the other.

## NativeAOT JSON Serialization

`Beskar.Time.Contracts` ships 15 reflection-free `JsonConverter<T>` implementations (with `ReadAsPropertyName` and `WriteAsPropertyName` support for dictionary keys such as `Dictionary<LocalDate, T>` and `Dictionary<YearMonth, T>`), and `Beskar.Time` ships `ZonedDateTimeJsonConverter`, `TimeJsonSerializerContext`, and `JsonSerializerOptions.AddBeskarTimeConverters(...)`.

```csharp
using System.Text.Json;
using Beskar.Time.Serialization;

// Source-generated NativeAOT context (zero reflection)
var json = JsonSerializer.Serialize(inBerlin, TimeJsonSerializerContext.Default.ZonedDateTime);
var roundtripped = JsonSerializer.Deserialize(json, TimeJsonSerializerContext.Default.ZonedDateTime);

// Or register converters onto custom JsonSerializerOptions
var options = new JsonSerializerOptions().AddBeskarTimeConverters();
```
