using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.DependencyInjection;
using Beskar.Time.Extensions;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Time.Tests;

public sealed class ConcurrencyAndDiStressTests
{
   [Test]
   public async Task ConcurrentTimeZoneBusinessCalendarCronAndClockOperationsRemainThreadSafe()
   {
      var provider = new SystemTimeZoneProvider();
      var calendar = BusinessCalendars.GermanyNational;
      var cron = CronSchedule.Parse("0 9 * * MON-FRI");
      var clock = FakeClock.FromUtc(2026, 6, 1, 12, 0, 0);
      var monitor = new ClockDriftMonitor(clock, clock, 10.Seconds());

      string[] zoneIds = ["UTC", "Europe/Berlin", "America/New_York", "Asia/Tokyo", "UTC+05:30", "Invalid/Zone"];

      var tasks = new Task[16];

      for (var worker = 0; worker < tasks.Length; worker++)
      {
         var id = worker;

         tasks[worker] = Task.Run(() =>
         {
            for (var i = 0; i < 100; i++)
            {
               var zid = zoneIds[(id + i) % zoneIds.Length];
               var zoneRes = provider.TryGetZone(zid.AsSpan());

               if (zoneRes.HasValue)
               {
                  var inst = clock.GetCurrentInstant();
                  var zoned = inst.InZone(zoneRes.Success);
                  _ = cron.GetNextOccurrence(zoned);
               }

               var year = 2000 + ((id + i) % 50);
               var date = new LocalDate(year, 4, 5);
               _ = calendar.IsBusinessDay(date);
               _ = calendar.AddBusinessDays(date, 3);

               if (i % 10 == 0)
               {
                  clock.AdvanceSeconds(1);
                  _ = monitor.CheckDrift();
               }
            }
         });
      }

      await Task.WhenAll(tasks);

      var finalInstant = clock.GetCurrentInstant();
      await Assert.That(finalInstant).IsGreaterThan(Instant.FromUtc(2026, 6, 1, 12, 0, 0));
   }

   [Test]
   public async Task DiRegistrationSupportsMultipleServiceProvidersAndClockAdapters()
   {
      var services = new ServiceCollection();
      services.AddBeskarTime(o =>
      {
         o.DefaultTimeZoneId = "Europe/Berlin";
         o.AdditionalBusinessCalendars.Add(BusinessCalendar.CreateBuilder("Custom-DI").Build());
      });

      await using var sp1 = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
      await using var sp2 = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

      var zc1 = sp1.GetRequiredService<ZonedClock>();
      var zc2 = sp2.GetRequiredService<ZonedClock>();
      var reg1 = sp1.GetRequiredService<IBusinessCalendarRegistry>();
      var reg2 = sp2.GetRequiredService<IBusinessCalendarRegistry>();

      await Assert.That(zc1.Zone.Id).IsEqualTo("Europe/Berlin");
      await Assert.That(zc2.Zone.Id).IsEqualTo("Europe/Berlin");
      await Assert.That(reg1.GetRequired("Custom-DI").Name).IsEqualTo("Custom-DI");
      await Assert.That(reg2.GetRequired("Custom-DI").Name).IsEqualTo("Custom-DI");

      var sysInstant = SystemClock.Instance.GetCurrentInstant();
      await Assert.That(sysInstant).IsGreaterThan(Instant.FromUtc(2020, 1, 1));

      var fakeTp = TimeProvider.System;
      var tpClock = fakeTp.ToBeskarClock();
      var adaptedTp = tpClock.ToTimeProvider();
      await Assert.That(adaptedTp.GetCurrentInstant()).IsGreaterThan(Instant.FromUtc(2020, 1, 1));

      var manualClock = FakeClock.FromUtc(2026, 8, 1, 10, 0, 0);
      var manualAdapted = new ClockTimeProviderAdapter(manualClock);
      await Assert.That(manualAdapted.GetUtcNow()).IsEqualTo(manualClock.GetCurrentInstant().ToDateTimeOffset());
   }
}
