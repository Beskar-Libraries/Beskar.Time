using BenchmarkDotNet.Attributes;
using Beskar.Audit.Recording;
using Beskar.Time.Audit;
using Beskar.Time.Calendars;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.EntityFrameworkCore.Converters;
using Beskar.Time.Extensions;
using Beskar.Time.Intervals;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Time.Benchmarks;

/// <summary>
/// Benchmarks for time zone lookups, DST mapping, Cron scheduling, business calendars, pooled interval algebra, and adapters.
/// </summary>
[MemoryDiagnoser]
public class TimeEngineAndAdapterBenchmarks
{
   private readonly ITimeZoneProvider _provider = DateTimeZoneProviders.System;
   private readonly DateTimeZone _berlin;
   private readonly TimeZoneInfo _bclBerlin;
   private readonly Instant _instant = Instant.FromUtc(2026, 7, 15, 12, 0, 0);
   private readonly DateTime _utcDateTime;
   private readonly LocalDateTime _springGapLocal = new(2026, 3, 29, 2, 30, 0);
   private readonly CronSchedule _cron = CronSchedule.Parse("0 9 * * MON-FRI");
   private readonly ZonedDateTime _zoned;
   private readonly BusinessCalendar _deCalendar = BusinessCalendars.GermanyNational;
   private readonly LocalDate _maundyThursday = new(2026, 4, 2);
   private readonly ZonedDateTime _slaStart;
   private readonly Interval[] _intervals8;
   private readonly Func<Instant, string> _efInstantToProvider;
   private readonly Func<string, Instant> _efInstantFromProvider;
   private readonly BeskarAuditTimeObserver _auditObserver;
   private readonly TimeEvent _infoEvent;

   /// <summary>Initializes engine and adapter benchmark fixtures.</summary>
   public TimeEngineAndAdapterBenchmarks()
   {
      _berlin = _provider.GetZone("Europe/Berlin");
      _bclBerlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
      _utcDateTime = _instant.ToDateTimeUtc();
      _zoned = _instant.InZone(_berlin);
      _slaStart = new LocalDateTime(2026, 4, 2, 15, 0).InZoneStrictly(_berlin);
      _auditObserver = new BeskarAuditTimeObserver(new AuditRecorder(new NoOpAuditSink()), recordInfoEvents: false);
      _infoEvent = new TimeEvent(TimeOperationKind.ZoneLookup, Succeeded: true, _instant, "Europe/Berlin");

      var converter = new InstantIsoStringValueConverter();
      _efInstantToProvider = converter.ConvertToProviderExpression.Compile();
      _efInstantFromProvider = converter.ConvertFromProviderExpression.Compile();

      var baseInstant = Instant.FromUtc(2026, 6, 1, 8, 0);
      _intervals8 =
      [
         Interval.FromStartAndDuration(baseInstant.PlusHours(6), 2.Hours()),
         Interval.FromStartAndDuration(baseInstant, 1.Hours()),
         Interval.FromStartAndDuration(baseInstant.PlusMinutes(30), 2.Hours()),
         Interval.FromStartAndDuration(baseInstant.PlusHours(4), 1.Hours()),
         Interval.FromStartAndDuration(baseInstant.PlusHours(4).PlusMinutes(30), 1.Hours()),
         Interval.FromStartAndDuration(baseInstant.PlusHours(10), 2.Hours()),
         Interval.FromStartAndDuration(baseInstant.PlusHours(11), 2.Hours()),
         Interval.FromStartAndDuration(baseInstant.PlusHours(15), 1.Hours())
      ];

      _ = _deCalendar.IsHoliday(_maundyThursday);
   }

   /// <summary>BCL baseline reading <see cref="TimeZoneInfo.GetUtcOffset(DateTime)"/>.</summary>
   [Benchmark(Baseline = true)]
   public TimeSpan BclTimeZoneInfoGetUtcOffset() => _bclBerlin.GetUtcOffset(_utcDateTime);

   /// <summary>Benchmarks O(log N) binary-searched UTC offset lookup on <see cref="SystemDateTimeZone"/>.</summary>
   [Benchmark]
   public UtcOffset SystemDateTimeZoneGetUtcOffset() => _berlin.GetUtcOffset(_instant);

   /// <summary>Benchmarks DST spring-forward gap classification via <see cref="DateTimeZone.MapLocal"/>.</summary>
   [Benchmark]
   public LocalMappingKind SystemDateTimeZoneMapLocalDstGap() => _berlin.MapLocal(_springGapLocal).Kind;

   /// <summary>Benchmarks zero-allocation cached span time zone lookup via <see cref="SystemTimeZoneProvider"/>.</summary>
   [Benchmark]
   public bool SystemTimeZoneProviderTryGetZoneSpan()
      => _provider.TryGetZone("Europe/Berlin".AsSpan()).HasValue;

   /// <summary>Benchmarks bitmask-accelerated next Cron occurrence computation.</summary>
   [Benchmark]
   public ZonedDateTime? CronGetNextOccurrence() => _cron.GetNextOccurrence(_zoned);

   /// <summary>Benchmarks adding 5 business days across Easter holidays in <c>DE-National</c>.</summary>
   [Benchmark]
   public LocalDate BusinessCalendarAddBusinessDays5() => _deCalendar.AddBusinessDays(_maundyThursday, 5);

   /// <summary>Benchmarks multi-day SLA working-hours calculation across Easter holidays.</summary>
   [Benchmark]
   public ZonedDateTime BusinessCalendarAddBusinessDuration6h() => _deCalendar.AddBusinessDuration(_slaStart, 6.Hours());

   /// <summary>Benchmarks stack-buffered zero-allocation interval coalescing and total duration calculation.</summary>
   [Benchmark]
   public Duration IntervalAlgebraTotalCoveredDuration8() => IntervalAlgebra.TotalCoveredDuration(_intervals8);

   /// <summary>Benchmarks <c>Beskar.Time.Validation</c> hot-path validation on valid temporal inputs.</summary>
   [Benchmark]
   public bool ValidationAdapterValidHotPath()
   {
      var ctx = new ValidationContext(options: ValidationOptions.Default);
      ctx.ValidateInstantRange("CreatedAt", _instant, Instant.UnixEpoch, Instant.MaxValue);
      ctx.ValidateBusinessDay("SettlementDate", _maundyThursday, _deCalendar);
      ctx.ValidateTimeZoneId("Zone", "Europe/Berlin".AsSpan(), _provider);
      ctx.ValidateCronExpression("Schedule", "0 9 * * MON-FRI".AsSpan());

      using var result = ctx.Complete();
      return result.IsValid;
   }

   /// <summary>Benchmarks EF Core <see cref="InstantIsoStringValueConverter"/> roundtrip conversion.</summary>
   [Benchmark]
   public Instant EfCoreInstantIsoConverterRoundtrip()
   {
      var wire = _efInstantToProvider(_instant);
      return _efInstantFromProvider(wire);
   }

   /// <summary>Benchmarks <see cref="BeskarAuditTimeObserver"/> filtered Info fast path.</summary>
   [Benchmark]
   public bool AuditObserverFilteredInfoFastPath()
      => _auditObserver.OnEventAsync(_infoEvent).IsCompletedSuccessfully;
}
