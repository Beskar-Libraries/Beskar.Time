using Beskar.Time.Contracts.Interfaces;

namespace Beskar.Time.TimeZones;

/// <summary>
/// Static entry points for discovering built-in <see cref="ITimeZoneProvider"/> instances.
/// </summary>
public static class DateTimeZoneProviders
{
   /// <summary>Gets the shared ICU/OS-backed <see cref="SystemTimeZoneProvider"/> supporting IANA and Windows IDs.</summary>
   public static ITimeZoneProvider System => SystemTimeZoneProvider.Instance;

   /// <summary>Gets the default <see cref="ITimeZoneProvider"/> used when no custom provider is configured.</summary>
   public static ITimeZoneProvider Default => SystemTimeZoneProvider.Instance;
}
