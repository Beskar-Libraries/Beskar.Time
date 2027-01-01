using System.Globalization;
using Beskar.Audit.Contracts.Enums;
using Beskar.Audit.Contracts.Interfaces;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Audit;

/// <summary>
/// Temporal observer forwarding DST rejections, unknown time zone lookups, request header anomalies, and clock drift alerts
/// into the tamper-evident <c>Beskar.Audit</c> SHA-256 hash-chained log.
/// </summary>
public sealed class BeskarAuditTimeObserver : ITimeObserver
{
   private const int MaxSanitizedFieldLength = 512;
   private static readonly TimeSpan AuditGraceTimeout = TimeSpan.FromSeconds(5);

   private readonly IAuditRecorder _recorder;
   private readonly bool _recordInfoEvents;

   /// <summary>Initializes a new <see cref="BeskarAuditTimeObserver"/>.</summary>
   public BeskarAuditTimeObserver(IAuditRecorder recorder, bool recordInfoEvents = false)
   {
      ArgumentNullException.ThrowIfNull(recorder);
      _recorder = recorder;
      _recordInfoEvents = recordInfoEvents;
   }

   /// <inheritdoc />
   public ValueTask OnEventAsync(TimeEvent timeEvent, CancellationToken ct = default)
   {
      ArgumentNullException.ThrowIfNull(timeEvent);

      var severity = ClassifySeverity(timeEvent);

      if (!_recordInfoEvents && timeEvent.Succeeded && severity == AuditSeverity.Info)
      {
         return ValueTask.CompletedTask;
      }

      return RecordEventAsync(timeEvent, severity, ct);
   }

   private async ValueTask RecordEventAsync(TimeEvent timeEvent, AuditSeverity severity, CancellationToken ct)
   {
      _ = ct;

      var eventCode = GetEventCode(timeEvent.Operation);
      var sanitizedZoneId = string.IsNullOrWhiteSpace(timeEvent.TimeZoneId)
         ? string.Empty
         : SanitizeField(timeEvent.TimeZoneId, 128);
      var zoneId = string.IsNullOrWhiteSpace(sanitizedZoneId) ? "global" : sanitizedZoneId;

      var sanitizedActorId = string.IsNullOrWhiteSpace(timeEvent.ActorId)
         ? null
         : SanitizeField(timeEvent.ActorId, 256);
      var actorId = string.IsNullOrWhiteSpace(sanitizedActorId) ? null : sanitizedActorId;

      try
      {
         using var auditCts = new CancellationTokenSource(AuditGraceTimeout);

         await _recorder.RecordRawAsync(
            eventCode: eventCode,
            scopeType: "time",
            scopeId: zoneId,
            actorId: actorId,
            targetId: zoneId,
            fields: (ref fields) =>
            {
               fields.Add("operation", timeEvent.Operation.ToFastString());
               fields.Add("succeeded", timeEvent.Succeeded);
               fields.Add("event_timestamp_utc", timeEvent.TimestampUtc.ToString("G", CultureInfo.InvariantCulture));

               if (!string.IsNullOrWhiteSpace(sanitizedZoneId))
               {
                  fields.Add("time_zone_id", zoneId);
               }

               if (timeEvent.DriftMilliseconds.HasValue)
               {
                  fields.Add("drift_milliseconds", timeEvent.DriftMilliseconds.Value);
               }

               if (!string.IsNullOrEmpty(timeEvent.Detail))
               {
                  var sanitizedDetail = SanitizeField(timeEvent.Detail, MaxSanitizedFieldLength);

                  if (!string.IsNullOrWhiteSpace(sanitizedDetail))
                  {
                     fields.Add("detail", sanitizedDetail);
                  }
               }

               if (!timeEvent.Succeeded)
               {
                  fields.Add("error_code", timeEvent.ErrorCode.ToFastString());

                  if (!string.IsNullOrEmpty(timeEvent.ErrorMessage))
                  {
                     var sanitizedError = SanitizeField(timeEvent.ErrorMessage, MaxSanitizedFieldLength);

                     if (!string.IsNullOrWhiteSpace(sanitizedError))
                     {
                        fields.Add("error_message", sanitizedError);
                     }
                  }
               }
            },
            message: timeEvent.Succeeded
               ? $"Time operation {timeEvent.Operation.ToFastString()} succeeded (zone {zoneId})."
               : $"Time operation {timeEvent.Operation.ToFastString()} failed ({timeEvent.ErrorCode.ToFastString()}).",
            severity: severity,
            category: "time",
            ct: auditCts.Token).ConfigureAwait(false);
      }
      catch
      {
         // ignored
      }
   }

   private static AuditSeverity ClassifySeverity(TimeEvent timeEvent)
   {
      if (timeEvent.ErrorCode is TimeErrorCode.ClockDriftExceeded or TimeErrorCode.ZoneMismatch)
      {
         return AuditSeverity.Security;
      }

      if (!timeEvent.Succeeded)
      {
         return AuditSeverity.Warning;
      }

      return AuditSeverity.Info;
   }

   private static string GetEventCode(TimeOperationKind operation)
      => operation switch
      {
         TimeOperationKind.ZoneLookup => "time.zone_lookup",
         TimeOperationKind.LocalMappingResolution => "time.local_mapping_resolution",
         TimeOperationKind.CronEvaluation => "time.cron_evaluation",
         TimeOperationKind.RecurrenceEvaluation => "time.recurrence_evaluation",
         TimeOperationKind.BusinessDayCalculation => "time.business_day_calculation",
         TimeOperationKind.ClockDriftCheck => "time.clock_drift_check",
         TimeOperationKind.RequestTimeZoneResolution => "time.request_time_zone_resolution",
         _ => "time.unknown"
      };

   private static string SanitizeField(string? value, int maxLength)
   {
      if (string.IsNullOrEmpty(value))
      {
         return string.Empty;
      }

      var len = Math.Min(value.Length, maxLength);

      if (len < value.Length && len > 0 && char.IsHighSurrogate(value[len - 1]))
      {
         len--;
      }

      if (len == 0)
      {
         return string.Empty;
      }

      var needsClean = len < value.Length;

      if (!needsClean)
      {
         for (var i = 0; i < len; i++)
         {
            var ch = value[i];

            if (IsUnsafeAuditChar(ch) || IsUnpairedSurrogate(value, i, len))
            {
               needsClean = true;
               break;
            }
         }
      }

      if (!needsClean)
      {
         return value;
      }

      return string.Create(len, value, static (span, src) =>
      {
         for (var i = 0; i < span.Length; i++)
         {
            var ch = src[i];
            span[i] = IsUnsafeAuditChar(ch) || IsUnpairedSurrogate(src, i, span.Length) ? ' ' : ch;
         }
      });
   }

   private static bool IsUnsafeAuditChar(char ch)
      => ch < 0x20
         || (ch >= 0x7F && ch <= 0x9F)
         || ch is '\u2028' or '\u2029' or '\u200E' or '\u200F' or '\u061C'
         || (ch >= '\u202A' && ch <= '\u202E')
         || (ch >= '\u2066' && ch <= '\u2069');

   private static bool IsUnpairedSurrogate(string source, int index, int length)
   {
      var ch = source[index];

      if (char.IsHighSurrogate(ch))
      {
         return index + 1 >= length || !char.IsLowSurrogate(source[index + 1]);
      }

      if (char.IsLowSurrogate(ch))
      {
         return index == 0 || !char.IsHighSurrogate(source[index - 1]);
      }

      return false;
   }
}
