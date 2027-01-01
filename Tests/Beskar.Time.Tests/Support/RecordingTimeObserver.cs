using System.Collections.Concurrent;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests.Support;

public sealed class RecordingTimeObserver : ITimeObserver
{
   private readonly ConcurrentQueue<TimeEvent> _events = new();

   public TimeEvent[] Events => [.. _events];

   public ValueTask OnEventAsync(TimeEvent timeEvent, CancellationToken ct = default)
   {
      _events.Enqueue(timeEvent);
      return ValueTask.CompletedTask;
   }
}
