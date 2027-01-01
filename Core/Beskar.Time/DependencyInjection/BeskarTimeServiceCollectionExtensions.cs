using Beskar.Time.Calendars;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Observers;
using Beskar.Time.TimeZones;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Time.DependencyInjection;

/// <summary>
/// Dependency-injection registration extensions for <c>Beskar.Time</c>.
/// </summary>
public static class BeskarTimeServiceCollectionExtensions
{
   extension(IServiceCollection services)
   {
      /// <summary>Registers core <c>Beskar.Time</c> clock, time zone provider, zoned clock, business calendar registry, and observer dispatcher services.</summary>
      public BeskarTimeBuilder AddBeskarTime(Action<BeskarTimeOptions>? configure = null)
      {
         ArgumentNullException.ThrowIfNull(services);

         var options = new BeskarTimeOptions();
         configure?.Invoke(options);

         if (!TimeZoneId.IsValidIdentifier(options.DefaultTimeZoneId.AsSpan()))
         {
            throw new ArgumentException($"DefaultTimeZoneId '{options.DefaultTimeZoneId}' is not a valid time zone identifier.", nameof(configure));
         }

         if (options.CoarseClockRefreshInterval is { } coarseCheck
             && (coarseCheck < CoarseClock.MinRefreshInterval || coarseCheck > CoarseClock.MaxRefreshInterval))
         {
            throw new ArgumentOutOfRangeException(nameof(configure), "CoarseClockRefreshInterval must be between 1 millisecond and 24 hours.");
         }

         var customClock = options.CustomClock;
         var customClockFactory = options.CustomClockFactory;
         var coarseInterval = options.CoarseClockRefreshInterval;
         var coarseAsTimeProvider = options.CoarseClockAsTimeProvider;
         var customProvider = options.CustomTimeZoneProvider;
         var defaultZoneId = options.DefaultTimeZoneId;
         var registerDefaults = options.RegisterDefaultBusinessCalendars;
         IBusinessCalendar[] extraCalendars = [.. options.AdditionalBusinessCalendars];

         if (coarseInterval.HasValue)
         {
            var interval = coarseInterval.Value;

            if (coarseAsTimeProvider)
            {
               services.Replace(ServiceDescriptor.Singleton<CoarseClock>(_ =>
                  new CoarseClock(interval, SystemClock.Instance, TimeProvider.System)));

               services.Replace(ServiceDescriptor.Singleton(BeskarTimeClockBuilderExtensions.CoarseClockTimeProviderFactory));
            }
            else
            {
               BeskarTimeClockBuilderExtensions.RemoveCoarseClockTimeProviderForwarder(services);
               services.Replace(ServiceDescriptor.Singleton<CoarseClock>(sp =>
               {
                  var tp = sp.GetRequiredService<TimeProvider>();
                  var backing = tp is IClock existing ? existing : new TimeProviderClock(tp);
                  return new CoarseClock(interval, backing, tp);
               }));
            }

            services.Replace(ServiceDescriptor.Singleton<IClock>(sp =>
               sp.GetRequiredService<CoarseClock>()));
         }
         else if (customClockFactory is not null)
         {
            services.TryAddSingleton(TimeProvider.System);
            services.Replace(ServiceDescriptor.Singleton<IClock>(customClockFactory));
         }
         else if (customClock is not null)
         {
            if (customClock is TimeProvider fakeProvider)
            {
               services.Replace(ServiceDescriptor.Singleton<TimeProvider>(fakeProvider));
            }
            else
            {
               services.TryAddSingleton(TimeProvider.System);
            }

            services.Replace(ServiceDescriptor.Singleton<IClock>(customClock));
         }
         else
         {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<IClock>(sp =>
            {
               var tp = sp.GetRequiredService<TimeProvider>();
               return tp is IClock existingClock ? existingClock : new TimeProviderClock(tp);
            });
         }

         services.TryAddSingleton<TimeObserverDispatcher>(sp =>
            new TimeObserverDispatcher(sp.GetServices<ITimeObserver>()));

         if (customProvider is not null)
         {
            services.TryAddSingleton<ITimeZoneProvider>(customProvider);
         }
         else
         {
            services.TryAddSingleton<ITimeZoneProvider>(sp => new SystemTimeZoneProvider(
               sp.GetRequiredService<TimeObserverDispatcher>(),
               sp.GetRequiredService<IClock>()));
         }

         services.TryAddSingleton<ZonedClock>(sp =>
         {
            var clock = sp.GetRequiredService<IClock>();
            var provider = sp.GetRequiredService<ITimeZoneProvider>();
            var zone = provider.GetZone(defaultZoneId);
            return new ZonedClock(clock, zone);
         });

         services.TryAddSingleton<IBusinessCalendarRegistry>(_ =>
         {
            var registry = new InMemoryBusinessCalendarRegistry(registerDefaults);

            for (var i = 0; i < extraCalendars.Length; i++)
            {
               registry.Register(extraCalendars[i]);
            }

            return registry;
         });

         return new BeskarTimeBuilder(services);
      }
   }
}
