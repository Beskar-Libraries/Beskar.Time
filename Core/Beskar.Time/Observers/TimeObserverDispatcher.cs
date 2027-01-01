using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Observers;

/// <summary>
/// Exception-shielded dispatcher fanning out <see cref="TimeEvent"/> records to registered <see cref="ITimeObserver"/> sinks.
/// </summary>
public sealed class TimeObserverDispatcher
{
   /// <summary>Shared no-op dispatcher used when no observers are registered.</summary>
   public static TimeObserverDispatcher Empty { get; } = new([]);

   private readonly ITimeObserver[] _observers;

   /// <summary>Initializes a new <see cref="TimeObserverDispatcher"/>.</summary>
   public TimeObserverDispatcher(IEnumerable<ITimeObserver> observers)
   {
      ArgumentNullException.ThrowIfNull(observers);

      var list = new List<ITimeObserver>();

      foreach (var observer in observers)
      {
         if (observer is not null)
         {
            list.Add(observer);
         }
      }

      _observers = [.. list];
   }

   /// <summary>Gets whether any observers are registered.</summary>
   public bool HasObservers => _observers.Length > 0;

   /// <summary>Dispatches <paramref name="timeEvent"/> to every observer, isolating and suppressing observer exceptions.</summary>
   public async ValueTask DispatchAsync(TimeEvent timeEvent, CancellationToken ct = default)
   {
      ArgumentNullException.ThrowIfNull(timeEvent);

      if (_observers.Length == 0)
      {
         return;
      }

      for (var i = 0; i < _observers.Length; i++)
      {
         try
         {
            await _observers[i].OnEventAsync(timeEvent, ct).ConfigureAwait(false);
         }
         catch
         {
            // ignored
         }
      }
   }

   /// <summary>Synchronously initiates dispatch of <paramref name="timeEvent"/> without letting observer failures surface to callers.</summary>
   public void DispatchFireAndForget(TimeEvent timeEvent)
   {
      ArgumentNullException.ThrowIfNull(timeEvent);

      if (_observers.Length == 0)
      {
         return;
      }

      for (var i = 0; i < _observers.Length; i++)
      {
         try
         {
            var vt = _observers[i].OnEventAsync(timeEvent, CancellationToken.None);

            if (vt.IsCompletedSuccessfully)
            {
               vt.GetAwaiter().GetResult();
            }
            else
            {
               _ = AwaitShieldedAsync(vt);
            }
         }
         catch
         {
            // ignored
         }
      }
   }

   private static async Task AwaitShieldedAsync(ValueTask vt)
   {
      try
      {
         await vt.ConfigureAwait(false);
      }
      catch
      {
         // ignored
      }
   }
}
