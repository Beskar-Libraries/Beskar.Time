using System.Collections.Concurrent;
using Beskar.Audit.Contracts.Interfaces;
using Beskar.Audit.Contracts.Models;

namespace Beskar.Time.Example;

/// <summary>
/// Thread-safe in-memory <see cref="IAuditSink"/> capturing hash-chained audit records with a deterministic wait barrier.
/// </summary>
public sealed class InMemoryAuditCaptureSink : IAuditSink
{
   private readonly ConcurrentQueue<AuditRecord> _records = new();
   private readonly SemaphoreSlim _signal = new(0, int.MaxValue);

   /// <summary>Gets all captured hash-chained audit records.</summary>
   public AuditRecord[] Captured => [.. _records];

   /// <inheritdoc />
   public ValueTask WriteAsync(AuditRecord record, CancellationToken ct = default)
   {
      _records.Enqueue(record);
      _signal.Release();
      return ValueTask.CompletedTask;
   }

   /// <summary>Waits until at least <paramref name="expectedCount"/> audit records have been written or <paramref name="timeout"/> elapses.</summary>
   public async Task WaitForCountAsync(int expectedCount, TimeSpan timeout)
   {
      using var cts = new CancellationTokenSource(timeout);

      while (_records.Count < expectedCount)
      {
         try
         {
            await _signal.WaitAsync(cts.Token).ConfigureAwait(false);
         }
         catch (OperationCanceledException)
         {
            break;
         }
      }
   }
}
