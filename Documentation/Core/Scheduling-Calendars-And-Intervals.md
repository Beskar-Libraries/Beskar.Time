# Scheduling, Business Calendars & Intervals

## Business Calendars & Multi-Day SLA Calculation

`BusinessCalendar` models weekends, fixed holidays, floating nth-weekday holidays (e.g. Thanksgiving, Memorial Day), Easter-relative holidays (Good Friday, Easter Monday, Ascension Day, Whit Monday), observed weekend shifting (`ObservedRule.NearestWeekday`, `NextMonday`, `PreviousFriday`), and per-day operating hours.

### Built-In Presets (`BusinessCalendars`)

| Preset | Name | Hours | Key Rules |
| :--- | :--- | :--- | :--- |
| `BusinessCalendars.IsoWeekdays` | `ISO-Weekdays` | `09:00-17:00` | Monday-Friday, no public holidays |
| `BusinessCalendars.Target2` | `TARGET2` | `07:00-18:00` | ECB/SEPA settlement holidays |
| `BusinessCalendars.GermanyNational` | `DE-National` | `08:00-17:00` | 9 nationwide statutory German holidays |
| `BusinessCalendars.UnitedStatesFederal` | `US-Federal` | `09:00-17:00` | 11 US federal holidays with `NearestWeekday` shifting and historical `firstYear` cutoffs |

Holiday lookups cache resolved dates per year in a bounded 256-year cache (`AddBusinessDays(date, 5)` executes in `75.79 ns`, `0 B`).

```csharp
using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.TimeZones;

var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
var de = BusinessCalendars.GermanyNational;

// Thursday 2026-04-02 -> skips Good Friday (04-03), weekend, Easter Monday (04-06) -> Tuesday 2026-04-07
var nextBiz = de.AddBusinessDays(new LocalDate(2026, 4, 2), 1);

// 6-hour SLA starting Thu 15:00 (2h left until 17:00, remaining 4h resume Tue 08:00 -> Tue 12:00)
var slaStart = new LocalDateTime(2026, 4, 2, 15, 0).InZoneStrictly(berlin);
var slaDeadline = de.AddBusinessDuration(slaStart, 6.Hours());
```

Create custom calendars with `BusinessCalendar.CreateBuilder(name)` and register them into DI via `BeskarTimeOptions.AdditionalBusinessCalendars` (resolved through `IBusinessCalendarRegistry`).

## DST-Safe Cron Scheduling

`CronSchedule` parses standard 5-field (`minute hour day-of-month month day-of-week`) and 6-field (`second minute hour ...`) expressions plus aliases (`@hourly`, `@daily`, `@weekly`, `@monthly`, `@yearly`, `MON-FRI`, `JAN-DEC`) into compact bitmasks with zero allocations during parsing and fast bit-scan lookup.

- **DST awareness**: `GetNextOccurrence(ZonedDateTime from, TransitionResolveMode resolveMode = TransitionResolveMode.Lenient)` resolves skipped spring-forward times and ambiguous fall-back times cleanly without skipping jobs or firing duplicate triggers unexpectedly.
- **Safety bounds**: Both `GetNextOccurrence` and `EnumerateOccurrences` enforce year `9999-12-31` boundaries so impossible patterns (such as `0 0 31 2 *`) terminate cleanly instead of looping or overflowing.

```csharp
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Scheduling;

var schedule = CronSchedule.Parse("30 2 * * *");
var beforeSpringGap = new LocalDateTime(2026, 3, 28, 12, 0).InZoneStrictly(berlin);
var nextRun = schedule.GetNextOccurrence(beforeSpringGap, TransitionResolveMode.Lenient);
// 2026-03-29T03:00:00+02:00[Europe/Berlin]
```

## Calendar-Native Recurrence Rules

`RecurrenceRule` builds deterministic `Daily`, `Weekly`, `Monthly`, and `Yearly` schedules with weekday filters, positive/negative day-of-month selectors (`-1` for last day of month), occurrence count limits (`Take`), end dates (`Until`), and explicit `TransitionResolveMode`:

```csharp
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Scheduling;

var monthEndBilling = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
   .OnDayOfMonth(-1)
   .Take(4)
   .Build();

var anchor = new LocalDateTime(2026, 1, 31, 18, 0).InZoneStrictly(berlin);
// Yields 2026-01-31, 2026-02-28, 2026-03-31, 2026-04-30 at 18:00 local Europe/Berlin time
foreach (var occurrence in monthEndBilling.EnumerateOccurrences(anchor))
{
   Console.WriteLine(occurrence);
}
```

## Zero-Allocation Interval Algebra

`IntervalAlgebra` operates on half-open `[Start, End)` `Interval` spans using stack buffers (`<= 32` intervals) and `Beskar.Memory.Owners.SpanOwner<Interval>` pooling for larger sets:

- `Coalesce(ReadOnlySpan<Interval>)` - sorts and merges overlapping or adjacent intervals.
- `Intersect(ReadOnlySpan<Interval>, ReadOnlySpan<Interval>)` - computes pairwise overlaps.
- `Subtract(Interval source, ReadOnlySpan<Interval> exclusions)` - carves out maintenance/blackout windows.
- `Gaps(Interval bounds, ReadOnlySpan<Interval> occupied)` - finds open availability slots within bounds.
- `TotalCoveredDuration(ReadOnlySpan<Interval>)` - computes exact union duration with `0 B` heap allocation (`68.03 ns` for 8 unsorted/overlapping intervals).

```csharp
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;

var shift = Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 8, 0), 10.Hours());
ReadOnlySpan<Interval> blackouts =
[
   Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 12, 0), 1.Hours()),
   Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 12, 30), 1.Hours())
];

var openSlices = IntervalAlgebra.Subtract(shift, blackouts); // [08:00..12:00), [13:30..18:00)
var openTotal = IntervalAlgebra.TotalCoveredDuration(openSlices); // PT8H30M (0 B)
```
