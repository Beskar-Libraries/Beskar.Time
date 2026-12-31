using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.TimeZones;

namespace Beskar.Time.DependencyInjection;

/// <summary>
/// Configuration options for <c>Beskar.Time</c> dependency-injection registration.
/// </summary>
public sealed class BeskarTimeOptions
{
   /// <summary>Gets or sets the default time zone identifier used for the singleton <see cref="ZonedClock"/> (defaults to <c>UTC</c>).</summary>
   public string DefaultTimeZoneId { get; set; } = "UTC";

   /// <summary>Gets or sets whether built-in business calendars (<c>ISO-Weekdays</c>, <c>TARGET2</c>, <c>DE-National</c>, <c>US-Federal</c>) are registered automatically.</summary>
   public bool RegisterDefaultBusinessCalendars { get; set; } = true;

   /// <summary>Gets or sets an optional custom <see cref="IClock"/> instance overriding the default <see cref="TimeProvider"/>-backed clock.</summary>
   public IClock? CustomClock { get; set; }

   /// <summary>Gets or sets an optional factory creating a custom <see cref="IClock"/> per <see cref="IServiceProvider"/>.</summary>
   public Func<IServiceProvider, IClock>? CustomClockFactory { get; set; }

   /// <summary>Gets or sets an optional refresh interval enabling a DI-owned timer-updated <see cref="CoarseClock"/>.</summary>
   public Duration? CoarseClockRefreshInterval { get; set; }

   /// <summary>Gets or sets whether an enabled <see cref="CoarseClock"/> is also registered as the DI <see cref="TimeProvider"/>.</summary>
   public bool CoarseClockAsTimeProvider { get; set; }

   /// <summary>Gets or sets an optional custom <see cref="ITimeZoneProvider"/> overriding <see cref="SystemTimeZoneProvider"/>.</summary>
   public ITimeZoneProvider? CustomTimeZoneProvider { get; set; }

   /// <summary>Gets the additional custom <see cref="IBusinessCalendar"/> instances registered at startup.</summary>
   public List<IBusinessCalendar> AdditionalBusinessCalendars { get; } = [];

   /// <summary>Configures a custom <see cref="IClock"/> instance.</summary>
   public BeskarTimeOptions UseClock(IClock clock)
   {
      ArgumentNullException.ThrowIfNull(clock);
      CustomClock = clock;
      CustomClockFactory = null;
      CoarseClockRefreshInterval = null;
      return this;
   }

   /// <summary>Configures a factory creating a custom <see cref="IClock"/> per service provider.</summary>
   public BeskarTimeOptions UseClock(Func<IServiceProvider, IClock> factory)
   {
      ArgumentNullException.ThrowIfNull(factory);
      CustomClockFactory = factory;
      CustomClock = null;
      CoarseClockRefreshInterval = null;
      return this;
   }

   /// <summary>Configures a lock-free timer-updated <see cref="CoarseClock"/> refreshing on <paramref name="refreshInterval"/> (default 10 ms).</summary>
   public BeskarTimeOptions UseCoarseClock(Duration? refreshInterval = null, bool alsoRegisterAsTimeProvider = false)
   {
      var interval = refreshInterval ?? CoarseClock.DefaultRefreshInterval;

      if (interval < CoarseClock.MinRefreshInterval || interval > CoarseClock.MaxRefreshInterval)
      {
         throw new ArgumentOutOfRangeException(
            nameof(refreshInterval),
            interval,
            "CoarseClock refresh interval must be between 1 millisecond and 24 hours.");
      }

      CoarseClockRefreshInterval = interval;
      CoarseClockAsTimeProvider = alsoRegisterAsTimeProvider;
      CustomClock = null;
      CustomClockFactory = null;
      return this;
   }

   /// <summary>Configures a lock-free timer-updated <see cref="CoarseClock"/> updating approximately <paramref name="updatesPerSecond"/> times per second (1 to 1,000 Hz).</summary>
   public BeskarTimeOptions UseCoarseClockFrequency(int updatesPerSecond, bool alsoRegisterAsTimeProvider = false)
   {
      if (updatesPerSecond < 1 || updatesPerSecond > 1_000)
      {
         throw new ArgumentOutOfRangeException(
            nameof(updatesPerSecond),
            updatesPerSecond,
            "CoarseClock frequency must be between 1 and 1,000 updates per second.");
      }

      var intervalTicks = Math.Max(TimeConstants.TicksPerMillisecond, TimeConstants.TicksPerSecond / updatesPerSecond);
      return UseCoarseClock(Duration.FromTicks(intervalTicks), alsoRegisterAsTimeProvider);
   }
}
