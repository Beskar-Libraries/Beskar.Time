using System.Collections.Concurrent;
using System.Globalization;
using Beskar.Memory.Results;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Exceptions;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Observers;

namespace Beskar.Time.TimeZones;

/// <summary>
/// Thread-safe, cached <see cref="ITimeZoneProvider"/> supporting IANA IDs, Windows IDs, <c>UTC</c>, and fixed-offset IDs.
/// </summary>
public sealed class SystemTimeZoneProvider : ITimeZoneProvider
{
   /// <summary>Shared default singleton instance backed by the host .NET runtime TZDB/ICU database.</summary>
   public static SystemTimeZoneProvider Instance { get; } = new();

   private readonly ConcurrentDictionary<string, DateTimeZone> _cache = new(StringComparer.Ordinal);
   private readonly TimeObserverDispatcher _observerDispatcher;
   private readonly IClock _clock;
   private readonly Lazy<IReadOnlyList<string>> _ids;

   /// <summary>Initializes a new <see cref="SystemTimeZoneProvider"/>.</summary>
   public SystemTimeZoneProvider(
      TimeObserverDispatcher? observerDispatcher = null,
      IClock? clock = null)
   {
      _observerDispatcher = observerDispatcher ?? TimeObserverDispatcher.Empty;
      _clock = clock ?? SystemClock.Instance;
      _ids = new Lazy<IReadOnlyList<string>>(BuildKnownIds, LazyThreadSafetyMode.ExecutionAndPublication);
   }

   /// <inheritdoc />
   public string VersionId => $"BCL-TimeZoneInfo-{Environment.Version}";

   /// <inheritdoc />
   public IReadOnlyList<string> Ids => _ids.Value;

   /// <inheritdoc />
   public DateTimeZone GetSystemDefault()
   {
      var local = TimeZoneInfo.Local;

      if (TimeZoneInfo.TryConvertWindowsIdToIanaId(local.Id, out var ianaId) && !string.IsNullOrEmpty(ianaId))
      {
         return _cache.GetOrAdd(ianaId, _ => SystemDateTimeZone.FromTimeZoneInfo(local, ianaId));
      }

      return _cache.GetOrAdd(local.Id, _ => SystemDateTimeZone.FromTimeZoneInfo(local, local.Id));
   }

   /// <inheritdoc />
   public DateTimeZone? GetZoneOrNull(string id)
   {
      if (string.IsNullOrEmpty(id))
      {
         return null;
      }

      var result = TryGetZone(id.AsSpan());
      return result.HasValue ? result.Success : null;
   }

   /// <inheritdoc />
   public DateTimeZone GetZone(string id)
   {
      ArgumentNullException.ThrowIfNull(id);

      var result = TryGetZone(id.AsSpan());

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new BeskarTimeZoneNotFoundException(id, result.Error.Message);
   }

   /// <inheritdoc />
   public Result<DateTimeZone, TimeError> TryGetZone(ReadOnlySpan<char> id)
   {
      if (!TimeZoneId.IsValidIdentifier(id))
      {
         NotifyLookupFailure(SanitizeForTelemetry(id), "Malformed time zone identifier.");
         return new Result<DateTimeZone, TimeError>(TimeError.InvalidTimeZone("Time zone identifier is empty or contains invalid characters."));
      }

      if (id.SequenceEqual("UTC".AsSpan())
          || id.SequenceEqual("Etc/UTC".AsSpan())
          || id.SequenceEqual("Etc/GMT".AsSpan())
          || id.SequenceEqual("Z".AsSpan()))
      {
         return new Result<DateTimeZone, TimeError>(DateTimeZone.Utc);
      }

      if (TryParseFixedOffsetZone(id, out var fixedZone))
      {
         return new Result<DateTimeZone, TimeError>(fixedZone);
      }

      var lookup = _cache.GetAlternateLookup<ReadOnlySpan<char>>();

      if (lookup.TryGetValue(id, out var cached))
      {
         return new Result<DateTimeZone, TimeError>(cached);
      }

      var key = new string(id);

      if (TimeZoneInfo.TryFindSystemTimeZoneById(key, out var tzInfo))
      {
         var zone = SystemDateTimeZone.FromTimeZoneInfo(tzInfo, key);
         var stored = _cache.GetOrAdd(key, zone);

         if (!string.Equals(zone.Id, key, StringComparison.Ordinal))
         {
            _cache.TryAdd(zone.Id, stored);
         }

         return new Result<DateTimeZone, TimeError>(stored);
      }

      NotifyLookupFailure(key, $"Time zone '{key}' was not found.");
      return new Result<DateTimeZone, TimeError>(TimeError.InvalidTimeZone($"Time zone '{key}' was not found.", key));
   }

   /// <inheritdoc />
   public bool Contains(ReadOnlySpan<char> id)
   {
      if (!TimeZoneId.IsValidIdentifier(id))
      {
         return false;
      }

      if (id.SequenceEqual("UTC".AsSpan())
          || id.SequenceEqual("Etc/UTC".AsSpan())
          || id.SequenceEqual("Etc/GMT".AsSpan())
          || id.SequenceEqual("Z".AsSpan()))
      {
         return true;
      }

      if (TryParseFixedOffsetZone(id, out _))
      {
         return true;
      }

      var lookup = _cache.GetAlternateLookup<ReadOnlySpan<char>>();

      if (lookup.ContainsKey(id))
      {
         return true;
      }

      return TimeZoneInfo.TryFindSystemTimeZoneById(new string(id), out _);
   }

   private static bool TryParseFixedOffsetZone(ReadOnlySpan<char> id, out DateTimeZone zone)
   {
      zone = DateTimeZone.Utc;
      ReadOnlySpan<char> offsetSpan;

      if (id.StartsWith("UTC+".AsSpan(), StringComparison.Ordinal) || id.StartsWith("UTC-".AsSpan(), StringComparison.Ordinal))
      {
         offsetSpan = id[3..];
      }
      else if (id.Length >= 3 && (id[0] == '+' || id[0] == '-'))
      {
         offsetSpan = id;
      }
      else
      {
         return false;
      }

      if (!UtcOffset.TryParse(offsetSpan, CultureInfo.InvariantCulture, out var offset))
      {
         return false;
      }

      zone = DateTimeZone.ForOffset(offset);
      return true;
   }

   private static IReadOnlyList<string> BuildKnownIds()
   {
      var set = new SortedSet<string>(StringComparer.Ordinal) { "UTC" };

      foreach (var tz in TimeZoneInfo.GetSystemTimeZones())
      {
         if (TimeZoneId.IsValidIdentifier(tz.Id.AsSpan()))
         {
            set.Add(tz.Id);
         }

         if (TimeZoneInfo.TryConvertWindowsIdToIanaId(tz.Id, out var iana)
             && !string.IsNullOrEmpty(iana)
             && TimeZoneId.IsValidIdentifier(iana.AsSpan()))
         {
            set.Add(iana);
         }
      }

      return [.. set];
   }

   private static string SanitizeForTelemetry(ReadOnlySpan<char> value)
   {
      if (value.Length > TimeZoneId.MaxLength)
      {
         return "<oversized>";
      }

      for (var i = 0; i < value.Length; i++)
      {
         var ch = value[i];

         if (IsUnsafeTelemetryChar(ch) || IsUnpairedSurrogate(value, i))
         {
            return "<invalid-control-chars>";
         }
      }

      return new string(value);
   }

   private static bool IsUnsafeTelemetryChar(char ch)
      => ch < 0x20
         || (ch >= 0x7F && ch <= 0x9F)
         || ch is '\u2028' or '\u2029' or '\u200E' or '\u200F' or '\u061C'
         || (ch >= '\u202A' && ch <= '\u202E')
         || (ch >= '\u2066' && ch <= '\u2069');

   private static bool IsUnpairedSurrogate(ReadOnlySpan<char> value, int index)
   {
      var ch = value[index];

      if (char.IsHighSurrogate(ch))
      {
         return index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]);
      }

      if (char.IsLowSurrogate(ch))
      {
         return index == 0 || !char.IsHighSurrogate(value[index - 1]);
      }

      return false;
   }

   private void NotifyLookupFailure(string id, string message)
   {
      if (!_observerDispatcher.HasObservers)
      {
         return;
      }

      _observerDispatcher.DispatchFireAndForget(new TimeEvent(
         Operation: TimeOperationKind.ZoneLookup,
         Succeeded: false,
         TimestampUtc: _clock.GetCurrentInstant(),
         TimeZoneId: id,
         ErrorCode: TimeErrorCode.InvalidTimeZone,
         ErrorMessage: message));
   }
}
