# Time Zones, DST & Clocks

## Time Zone Providers & O(log N) Transitions

`DateTimeZoneProviders.System` (`SystemTimeZoneProvider`) wraps the platform ICU/OS time zone database with:

- **Precomputed transition tables**: `SystemDateTimeZone` precomputes exact DST transition intervals across `1900..2100` at load time and resolves `GetZoneInterval(Instant)` / `GetUtcOffset(Instant)` via O(log N) binary search (`11.41 ns`, `0 B` vs. `18.31 ns` for BCL `TimeZoneInfo.GetUtcOffset`).
- **Bounded extended year cache**: Instants outside `1900..2100` compute per-year transition intervals on demand in a bounded 256-year cache so unbounded historical queries cannot grow memory indefinitely.
- **Zero-allocation warm span lookups**: `ITimeZoneProvider.TryGetZone(ReadOnlySpan<char>)` uses `ConcurrentDictionary.GetAlternateLookup<ReadOnlySpan<char>>()` to return cached zones without allocating a `string` (`21.25 ns`, `0 B`).
- **Canonical IANA & Windows interoperability**: Both `"Europe/Berlin"` and Windows identifiers like `"W. Europe Standard Time"` normalize to canonical IANA identifiers automatically.
- **Custom zones**: `FixedDateTimeZone` handles constant-offset zones (`DateTimeZone.Utc`, `DateTimeZone.ForOffset(...)`), and `RuleDateTimeZone` lets you supply deterministic, explicit `ZoneInterval` tables for tests or synthetic jurisdictions.

## Explicit DST Transition Resolution

Mapping a wall-clock `LocalDateTime` into a `DateTimeZone` produces a `ZoneLocalMapping` classifying every possible case:

| `LocalMappingKind` | Meaning | Example (`Europe/Berlin`, 2026) |
| :--- | :--- | :--- |
| `Unambiguous` | Exactly one valid instant | `2026-07-15T12:00` |
| `Skipped` | Non-existent spring-forward gap | `2026-03-29T02:30` (clocks jump `02:00 -> 03:00`) |
| `Ambiguous` | Repeated fall-back overlap | `2026-10-25T02:30` (occurs at `+02:00` and `+01:00`) |

Resolve mappings explicitly via `TransitionResolveMode` or non-throwing `TryResolve`:

```csharp
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.TimeZones;

var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
var gapLocal = new LocalDateTime(2026, 3, 29, 2, 30, 0);
var mapping = berlin.MapLocal(gapLocal);

var strict = mapping.TryResolve(TransitionResolveMode.Strict);       // Failed: SkippedLocalTime
var lenient = mapping.Resolve(TransitionResolveMode.Lenient);        // 2026-03-29T03:00:00+02:00[Europe/Berlin]
var shifted = mapping.Resolve(TransitionResolveMode.ShiftForward);   // 2026-03-29T03:30:00+02:00[Europe/Berlin]

var overlap = berlin.MapLocal(new LocalDateTime(2026, 10, 25, 2, 30, 0));
var earlier = overlap.First(); // 2026-10-25T02:30:00+02:00[Europe/Berlin]
var later = overlap.Last();    // 2026-10-25T02:30:00+01:00[Europe/Berlin]
```

## Clocks: System, Coarse, Custom & Deterministic Testing

Every time-dependent API accepts `IClock` (and `FakeClock` / `CoarseClock` also inherit BCL `TimeProvider`, bridging both ecosystems cleanly).

| Clock Type | Typical Read Cost | Use Case |
| :--- | ---: | :--- |
| `SystemClock.Instance` | ~23.4 ns, 0 B | Exact wall-clock UTC reads backed by `DateTimeOffset.UtcNow` |
| `CoarseClock` | **0.94 ns** (ticks) / **1.38 ns** (`Instant`), 0 B | High-throughput telemetry, caches, rate limiters, metrics, expiry sweeps |
| `TimeProviderClock` | ~23 ns, 0 B | Adapting any existing BCL `TimeProvider` to `IClock` |
| `ZonedClock` | ~35 ns, 0 B | Reading `GetCurrentZonedDateTime()`, `GetCurrentLocalDate()`, etc. in a fixed zone |
| `FakeClock` | ~3 ns, 0 B | 100% deterministic unit tests with manual `Advance(...)`, `JumpWallClock(...)`, and `ITimer` firing |

### Lock-Free Timer-Refreshed `CoarseClock`

Modeled after `Beskar.Cache`'s `CoarseCacheClock`, `CoarseClock` runs a single background `ITimer` (with `ExecutionContext.SuppressFlow()`) that refreshes a cached 64-bit Unix tick field at a fixed cadence (`1 ms` to `24 h`, default `10 ms` / `100 Hz`). Readers perform a single `Volatile.Read` with zero locks and zero OS syscalls.

- `CoarseClock.Shared` provides a process-wide 100 Hz singleton protected against accidental disposal.
- `CoarseClock.CreateWithFrequency(updatesPerSecond)` configures `1..1_000 Hz`.
- Direct hot-path properties: `CurrentUnixTimeTicks`, `CurrentUnixTimeMilliseconds` (exact floor division even for pre-1970 timestamps), `GetCurrentInstant()`, and `GetUtcNow()`.

### Configuring Custom Clocks & `CoarseClock` via DI

Configure clock strategy either through `AddBeskarTime(o => ...)` options or fluently on `BeskarTimeBuilder`:

```csharp
using Beskar.Time.Clocks;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Microsoft.Extensions.DependencyInjection;

// Option 1: Lock-free timer-refreshed CoarseClock by frequency (e.g., 100 updates/sec = 10 ms)
services.AddBeskarTime(o => o.DefaultTimeZoneId = "Europe/Berlin")
   .UseCoarseClockFrequency(updatesPerSecond: 100, alsoRegisterAsTimeProvider: true);

// Option 2: CoarseClock by explicit refresh Duration
services.AddBeskarTime()
   .UseCoarseClock(refreshInterval: 25.Milliseconds());

// Option 3: Custom IClock instance, DI factory, or DI-activated singleton type
services.AddBeskarTime().UseClock(myCustomClock);
services.AddBeskarTime().UseClock<MyCustomHardwareClock>();
services.AddBeskarTime().UseClock(sp => new MyCustomClock(sp.GetRequiredService<TimeProvider>()));
```

When `alsoRegisterAsTimeProvider` is `false` (default), `CoarseClock` backs itself with whatever `TimeProvider` is registered in DI - so registering a `FakeClock` as `TimeProvider` in tests drives `CoarseClock` timers with 100% determinism and zero `Thread.Sleep`.

## Clock Drift Monitoring & Shielded Observers

`ClockDriftMonitor` tracks divergence between wall-clock `IClock` and monotonic `TimeProvider` timestamps (such as sudden NTP step adjustments) and emits `TimeEvent` telemetry with `TimeErrorCode.ClockDriftExceeded` through `TimeObserverDispatcher`.

All `ITimeObserver` notifications are shielded so a failing observer never turns a normal time operation into an unhandled exception.
