using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Beskar.Audit.DependencyInjection;
using Beskar.Time.AspNetCore;
using Beskar.Time.Audit;
using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Example;
using Beskar.Time.Extensions;
using Beskar.Time.Formatting;
using Beskar.Time.Intervals;
using Beskar.Time.Observers;
using Beskar.Time.Scheduling;
using Beskar.Time.Serialization;
using Beskar.Time.TimeZones;
using Beskar.Time.Validation;
using Beskar.Validation.Contracts.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

Console.WriteLine("=== Beskar.Time Production Walkthrough ===");
Console.WriteLine();

Console.WriteLine("1. Blittable Nanosecond Value Types, RFC 9557 & NativeAOT JSON");
var instantBlittable = !RuntimeHelpers.IsReferenceOrContainsReferences<Instant>();
var offsetDtBlittable = !RuntimeHelpers.IsReferenceOrContainsReferences<OffsetDateTime>();
var instantBytes = Unsafe.SizeOf<Instant>();
var durationBytes = Unsafe.SizeOf<Duration>();
var localDateBytes = Unsafe.SizeOf<LocalDate>();
var localTimeBytes = Unsafe.SizeOf<LocalTime>();
var offsetDtBytes = Unsafe.SizeOf<OffsetDateTime>();

var nowUtc = Instant.FromUtc(2026, 12, 31, 17, 41, 34, millisecond: 123, microsecond: 456, nanosecond: 789);
var berlin = DateTimeZoneProviders.System.GetZone("Europe/Berlin");
var newYork = DateTimeZoneProviders.System.GetZone("America/New_York");
var tokyo = DateTimeZoneProviders.System.GetZone("Asia/Tokyo");

var inBerlin = nowUtc.InZone(berlin);
var inNewYork = inBerlin.WithZone(newYork);
var inTokyo = inBerlin.WithZone(tokyo);

var jsonInstant = JsonSerializer.Serialize(nowUtc, TimeJsonSerializerContext.Default.Instant);
var jsonZoned = JsonSerializer.Serialize(inBerlin, TimeJsonSerializerContext.Default.ZonedDateTime);
var roundtrippedZoned = JsonSerializer.Deserialize(jsonZoned, TimeJsonSerializerContext.Default.ZonedDateTime);
var httpDate = HttpDateFormat.Format(nowUtc);

Console.WriteLine($"   Blittable: Instant={instantBlittable} ({instantBytes.ToString(CultureInfo.InvariantCulture)}B), Duration={durationBytes.ToString(CultureInfo.InvariantCulture)}B, LocalDate={localDateBytes.ToString(CultureInfo.InvariantCulture)}B, LocalTime={localTimeBytes.ToString(CultureInfo.InvariantCulture)}B, OffsetDateTime={offsetDtBlittable} ({offsetDtBytes.ToString(CultureInfo.InvariantCulture)}B)");
Console.WriteLine($"   Berlin : {inBerlin.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine($"   NewYork: {inNewYork.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine($"   Tokyo  : {inTokyo.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine($"   AOT JSON Instant: {jsonInstant}");
Console.WriteLine($"   AOT JSON RFC 9557: {jsonZoned} -> Roundtrip match={roundtrippedZoned == inBerlin}");
Console.WriteLine($"   RFC 9110 HTTP Date: {httpDate}");
Console.WriteLine();

Console.WriteLine("2. DST Spring-Forward Gap & Fall-Back Overlap Resolution");
var springGapLocal = new LocalDateTime(2026, 3, 29, 2, 30, 0);
var springMapping = berlin.MapLocal(springGapLocal);
var springLenient = springMapping.Resolve(TransitionResolveMode.Lenient);
var springShifted = springMapping.Resolve(TransitionResolveMode.ShiftForward);
var springStrict = springMapping.TryResolve(TransitionResolveMode.Strict);

var springStrictSummary = springStrict.Failed
   ? $"Rejected ({springStrict.Error.Code.ToFastString()})"
   : springStrict.Success.ToString("G", CultureInfo.InvariantCulture);

var fallOverlapLocal = new LocalDateTime(2026, 10, 25, 2, 30, 0);
var fallMapping = berlin.MapLocal(fallOverlapLocal);
var fallEarlier = fallMapping.First();
var fallLater = fallMapping.Last();

Console.WriteLine($"   2026-03-29T02:30 in Europe/Berlin -> Kind={springMapping.Kind.ToFastString()}, Strict={springStrictSummary}");
Console.WriteLine($"   Lenient={springLenient.ToString("G", CultureInfo.InvariantCulture)} | ShiftForward={springShifted.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine($"   2026-10-25T02:30 in Europe/Berlin -> Kind={fallMapping.Kind.ToFastString()}, Earlier={fallEarlier.ToString("G", CultureInfo.InvariantCulture)}, Later={fallLater.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine();

Console.WriteLine("3. Business Calendars (Easter Computation) & Multi-Day SLA Calculator");
var easter2026 = LocalDate.EasterSunday(2026);
var deCal = BusinessCalendars.GermanyNational;
var thursdayBeforeEaster = new LocalDate(2026, 4, 2);
var nextBusinessAfterMaundy = deCal.AddBusinessDays(thursdayBeforeEaster, 1);
var slaStart = new LocalDateTime(2026, 4, 2, 15, 0).InZoneStrictly(berlin);
var slaDeadline = deCal.AddBusinessDuration(slaStart, 6.Hours());

Console.WriteLine($"   Easter Sunday 2026: {easter2026.ToString("G", CultureInfo.InvariantCulture)} (Good Friday={easter2026.PlusDays(-2).ToString("G", CultureInfo.InvariantCulture)}, Easter Monday={easter2026.PlusDays(1).ToString("G", CultureInfo.InvariantCulture)})");
Console.WriteLine($"   DE-National +1 business day from {thursdayBeforeEaster.ToString("G", CultureInfo.InvariantCulture)} -> {nextBusinessAfterMaundy.ToString("G", CultureInfo.InvariantCulture)} (skips Good Friday, weekend, Easter Monday)");
Console.WriteLine($"   6h SLA from {slaStart.ToString("G", CultureInfo.InvariantCulture)} -> {slaDeadline.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine();

Console.WriteLine("4. DST-Safe Cron, Calendar Recurrence & Zero-Alloc Interval Algebra");
var weekdayCron = CronSchedule.Parse("30 2 * * *");
var beforeSpringDst = new LocalDateTime(2026, 3, 28, 12, 0).InZoneStrictly(berlin);
var nextCron = weekdayCron.GetNextOccurrence(beforeSpringDst, TransitionResolveMode.Lenient);

var monthlyLastDayRule = RecurrenceRule.Create(RecurrenceFrequency.Monthly)
   .OnDayOfMonth(-1)
   .Take(4)
   .Build();

var recurStart = new LocalDateTime(2026, 1, 31, 18, 0).InZoneStrictly(berlin);
var monthEnds = string.Join(", ", monthlyLastDayRule.EnumerateOccurrences(recurStart).Select(z => z.Date.ToString("G", CultureInfo.InvariantCulture)));

var dayWindow = Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 8, 0), 10.Hours());
ReadOnlySpan<Interval> blackouts =
[
   Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 12, 0), 1.Hours()),
   Interval.FromStartAndDuration(Instant.FromUtc(2026, 6, 1, 12, 30), 1.Hours())
];

var remainingWindows = IntervalAlgebra.Subtract(dayWindow, blackouts);
var availableDuration = IntervalAlgebra.TotalCoveredDuration(remainingWindows);

Console.WriteLine($"   Cron '30 2 * * *' across spring-forward gap -> {(nextCron.HasValue ? nextCron.Value.ToString("G", CultureInfo.InvariantCulture) : "none")}");
Console.WriteLine($"   Monthly end-of-month recurrence -> [{monthEnds}]");
Console.WriteLine($"   10h window minus overlapping [12:00..13:00] & [12:30..13:30] blackouts -> {remainingWindows.Length.ToString(CultureInfo.InvariantCulture)} slices, Total={availableDuration.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine();

Console.WriteLine("5. High-Throughput Lock-Free CoarseClock (Timer-Refreshed) & Custom DI Clock");
var coarseBacking = FakeClock.FromUtc(2026, 12, 31, 12, 0, 0);
var coarseServices = new ServiceCollection();
coarseServices.AddSingleton<TimeProvider>(coarseBacking);
coarseServices.AddBeskarTime().UseCoarseClockFrequency(updatesPerSecond: 100);

await using (var coarseProvider = coarseServices.BuildServiceProvider(new ServiceProviderOptions
{
   ValidateOnBuild = true,
   ValidateScopes = true
}))
{
   var resolvedClock = coarseProvider.GetRequiredService<IClock>();
   var coarseClock = coarseProvider.GetRequiredService<CoarseClock>();

   var t0 = resolvedClock.GetCurrentInstant();
   coarseBacking.Advance(4.Milliseconds());
   var tMid = resolvedClock.GetCurrentInstant();
   coarseBacking.Advance(6.Milliseconds());
   var tTick1 = resolvedClock.GetCurrentInstant();
   coarseBacking.Advance(20.Milliseconds());
   var tTick3 = resolvedClock.GetCurrentInstant();

   Console.WriteLine($"   CoarseClock @ 100 Hz (RefreshInterval={coarseClock.RefreshInterval.ToString("G", CultureInfo.InvariantCulture)}): Refreshes={coarseClock.RefreshCount.ToString(CultureInfo.InvariantCulture)}");
   Console.WriteLine($"   t0={t0.ToString("G", CultureInfo.InvariantCulture)} | +4ms cached={tMid.ToString("G", CultureInfo.InvariantCulture)} | +10ms tick={tTick1.ToString("G", CultureInfo.InvariantCulture)} | +30ms tick={tTick3.ToString("G", CultureInfo.InvariantCulture)}");
}

Console.WriteLine();

Console.WriteLine("6. Beskar.Time.Validation + Beskar.Time.Audit + Beskar.Time.AspNetCore");
var fakeClock = FakeClock.FromUtc(2026, 12, 31, 12, 0, 0);
var auditSink = new InMemoryAuditCaptureSink();

var services = new ServiceCollection();
services.AddBeskarAudit().AddSink(auditSink);
services.AddBeskarTime(o =>
   {
      o.UseClock(fakeClock);
      o.DefaultTimeZoneId = "Europe/Berlin";
   })
   .UseBeskarAudit()
   .AddAspNetCore(o =>
   {
      o.HeaderName = "X-Time-Zone";
      o.DefaultTimeZoneId = "UTC";
   });

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
   ValidateOnBuild = true,
   ValidateScopes = true
});

var validationContext = new ValidationContext(options: ValidationOptions.Default);
validationContext.ValidateTimeZoneId("ClientTimeZone", "Europe/Berlin", provider.GetRequiredService<ITimeZoneProvider>());
validationContext.ValidateTimeZoneId("BadTimeZone", "Mars/Olympus_Mons", provider.GetRequiredService<ITimeZoneProvider>());
validationContext.ValidateMinimumAge("BirthDate", new LocalDate(2012, 5, 1), 18, new LocalDate(2026, 12, 31));
validationContext.ValidateWithinBusinessHours("SupportTicketAt", slaStart, deCal);
validationContext.ValidateCronExpression("Cron", "0 9 * * MON-FRI");

using (var validationResult = validationContext.Complete())
{
   Console.WriteLine($"   Validation errors: {validationResult.Errors.Length.ToString(CultureInfo.InvariantCulture)}");

   for (var i = 0; i < validationResult.Errors.Length; i++)
   {
      var err = validationResult.Errors[i];
      Console.WriteLine($"   - [{err.Code}] {err.PropertyPath}: {err.Message}");
   }
}

var driftMonitor = new ClockDriftMonitor(
   fakeClock,
   fakeClock,
   maxAllowedDrift: 500.Milliseconds(),
   provider.GetRequiredService<TimeObserverDispatcher>());

fakeClock.JumpWallClock(5.Seconds());
var driftCheck = driftMonitor.CheckDrift();

var driftSummary = driftCheck.Failed
   ? $"Exceeded ({driftCheck.Error.Code.ToFastString()})"
   : $"WithinThreshold ({driftCheck.Success.Drift.ToString("G", CultureInfo.InvariantCulture)})";

Console.WriteLine($"   ClockDriftMonitor after +5s NTP jump: {driftSummary}");

var middleware = provider.GetRequiredService<BeskarRequestTimeZoneMiddleware>();
await using (var scope = provider.CreateAsyncScope())
{
   var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
   httpContext.Request.Headers["X-Time-Zone"] = "Asia/Tokyo";
   httpContext.Response.SetLastModified(nowUtc);

   await middleware.InvokeAsync(httpContext, ctx =>
   {
      var accessor = ctx.RequestServices.GetRequiredService<IRequestTimeZoneAccessor>();
      Console.WriteLine($"   ASP.NET Core Middleware resolved: Zone={accessor.TimeZone.Id}, FromRequest={accessor.WasResolvedFromRequest}, Now={accessor.Clock.GetCurrentZonedDateTime().ToString("G", CultureInfo.InvariantCulture)}");
      return Task.CompletedTask;
   });
}

await auditSink.WaitForCountAsync(expectedCount: 1, timeout: TimeSpan.FromSeconds(2));
Console.WriteLine($"   Beskar.Audit hash-chained records captured: {auditSink.Captured.Length.ToString(CultureInfo.InvariantCulture)}");
Console.WriteLine();

Console.WriteLine("7. Beskar.Time.EntityFrameworkCore SQLite Persistence");
await using var sqliteConnection = new SqliteConnection("Data Source=:memory:");
await sqliteConnection.OpenAsync();

var dbOptions = new DbContextOptionsBuilder<ExampleScheduleDbContext>()
   .UseSqlite(sqliteConnection)
   .Options;

await using var db = new ExampleScheduleDbContext(dbOptions);
await db.Database.EnsureCreatedAsync();

db.Deployments.Add(new ScheduledDeploymentEntity
{
   ReleaseCode = "REL-2026.12",
   CreatedAtUtc = nowUtc,
   MaintenanceStart = inBerlin,
   ReleaseDate = new LocalDate(2026, 12, 31),
   CutoffTime = new LocalTime(22, 30, 0),
   ExpectedDuration = 2.Hours() + 15.Minutes(),
   SupportPeriod = new Period(years: 2, months: 6),
   BillingCycle = new YearMonth(2026, 12),
   AnnualRenewal = new AnnualDate(12, 31),
   OwnerTimeZone = new TimeZoneId("Europe/Berlin"),
   FreezeDates = new DateInterval(new LocalDate(2026, 12, 24), new LocalDate(2027, 1, 2)),
   RolloutWindow = dayWindow
});

await db.SaveChangesAsync();

var loaded = await db.Deployments.AsNoTracking().SingleAsync();
Console.WriteLine($"   Loaded {loaded.ReleaseCode}: CreatedAt={loaded.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture)}, Start={loaded.MaintenanceStart.ToString("G", CultureInfo.InvariantCulture)}, Cycle={loaded.BillingCycle.ToString("G", CultureInfo.InvariantCulture)}, Renewal={loaded.AnnualRenewal.ToString("G", CultureInfo.InvariantCulture)}, Freeze={loaded.FreezeDates.ToString("G", CultureInfo.InvariantCulture)}");
Console.WriteLine();
Console.WriteLine("All Beskar.Time walkthrough stages completed cleanly.");
