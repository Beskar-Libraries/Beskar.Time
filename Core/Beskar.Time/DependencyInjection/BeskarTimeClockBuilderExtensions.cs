using System.Diagnostics.CodeAnalysis;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Time.DependencyInjection;

/// <summary>
/// Fluent <see cref="BeskarTimeBuilder"/> extensions for configuring custom <see cref="IClock"/> implementations and high-throughput timer-updated <see cref="CoarseClock"/> instances.
/// </summary>
public static class BeskarTimeClockBuilderExtensions
{
   internal static readonly Func<IServiceProvider, TimeProvider> CoarseClockTimeProviderFactory =
      static sp => sp.GetRequiredService<CoarseClock>();

   internal static void RemoveCoarseClockTimeProviderForwarder(IServiceCollection services)
   {
      for (var i = services.Count - 1; i >= 0; i--)
      {
         var descriptor = services[i];

         if (descriptor.ServiceType == typeof(TimeProvider)
             && ReferenceEquals(descriptor.ImplementationFactory, CoarseClockTimeProviderFactory))
         {
            services.RemoveAt(i);
         }
      }

      services.TryAddSingleton(TimeProvider.System);
   }

   extension(BeskarTimeBuilder builder)
   {
      /// <summary>Replaces the active <see cref="IClock"/> with a specific <paramref name="clock"/> instance.</summary>
      public BeskarTimeBuilder UseClock(IClock clock)
      {
         ArgumentNullException.ThrowIfNull(builder);
         ArgumentNullException.ThrowIfNull(clock);

         builder.Services.Replace(ServiceDescriptor.Singleton<IClock>(clock));

         if (clock is TimeProvider provider)
         {
            builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(provider));
         }

         return builder;
      }

      /// <summary>Replaces the active <see cref="IClock"/> using a custom DI factory.</summary>
      public BeskarTimeBuilder UseClock(Func<IServiceProvider, IClock> factory)
      {
         ArgumentNullException.ThrowIfNull(builder);
         ArgumentNullException.ThrowIfNull(factory);

         builder.Services.Replace(ServiceDescriptor.Singleton<IClock>(factory));
         return builder;
      }

      /// <summary>Replaces the active <see cref="IClock"/> with a DI-activated singleton of type <typeparamref name="TClock"/>.</summary>
      public BeskarTimeBuilder UseClock<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TClock>()
         where TClock : class, IClock
      {
         ArgumentNullException.ThrowIfNull(builder);

         builder.Services.Replace(ServiceDescriptor.Singleton<IClock, TClock>());
         return builder;
      }

      /// <summary>Replaces the active <see cref="IClock"/> with a lock-free timer-updated <see cref="CoarseClock"/> refreshing on <paramref name="refreshInterval"/> (default 10 ms).</summary>
      public BeskarTimeBuilder UseCoarseClock(
         Duration? refreshInterval = null,
         bool alsoRegisterAsTimeProvider = false)
      {
         ArgumentNullException.ThrowIfNull(builder);

         var interval = refreshInterval ?? CoarseClock.DefaultRefreshInterval;

         if (interval < CoarseClock.MinRefreshInterval || interval > CoarseClock.MaxRefreshInterval)
         {
            throw new ArgumentOutOfRangeException(
               nameof(refreshInterval),
               interval,
               "CoarseClock refresh interval must be between 1 millisecond and 24 hours.");
         }

         if (alsoRegisterAsTimeProvider)
         {
            builder.Services.Replace(ServiceDescriptor.Singleton<CoarseClock>(_ =>
               new CoarseClock(interval, SystemClock.Instance, TimeProvider.System)));

            builder.Services.Replace(ServiceDescriptor.Singleton(CoarseClockTimeProviderFactory));
         }
         else
         {
            RemoveCoarseClockTimeProviderForwarder(builder.Services);

            builder.Services.Replace(ServiceDescriptor.Singleton<CoarseClock>(sp =>
            {
               var tp = sp.GetRequiredService<TimeProvider>();
               var backing = tp is IClock existing ? existing : new TimeProviderClock(tp);
               return new CoarseClock(interval, backing, tp);
            }));
         }

         builder.Services.Replace(ServiceDescriptor.Singleton<IClock>(sp =>
            sp.GetRequiredService<CoarseClock>()));

         return builder;
      }

      /// <summary>Replaces the active <see cref="IClock"/> with a lock-free timer-updated <see cref="CoarseClock"/> updating approximately <paramref name="updatesPerSecond"/> times per second (1 to 1,000 Hz).</summary>
      public BeskarTimeBuilder UseCoarseClockFrequency(
         int updatesPerSecond,
         bool alsoRegisterAsTimeProvider = false)
      {
         ArgumentNullException.ThrowIfNull(builder);

         if (updatesPerSecond < 1 || updatesPerSecond > 1_000)
         {
            throw new ArgumentOutOfRangeException(
               nameof(updatesPerSecond),
               updatesPerSecond,
               "CoarseClock frequency must be between 1 and 1,000 updates per second.");
         }

         var intervalTicks = Math.Max(TimeConstants.TicksPerMillisecond, TimeConstants.TicksPerSecond / updatesPerSecond);
         return builder.UseCoarseClock(Duration.FromTicks(intervalTicks), alsoRegisterAsTimeProvider);
      }
   }
}
