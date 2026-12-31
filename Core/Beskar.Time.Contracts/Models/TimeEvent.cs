using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Interfaces;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Immutable diagnostic or security-relevant temporal event emitted to <see cref="ITimeObserver"/> sinks.
/// </summary>
public sealed record TimeEvent(
   TimeOperationKind Operation,
   bool Succeeded,
   Instant TimestampUtc,
   string? TimeZoneId = null,
   string? ActorId = null,
   TimeErrorCode ErrorCode = TimeErrorCode.None,
   string? ErrorMessage = null,
   string? Detail = null,
   long? DriftMilliseconds = null);
