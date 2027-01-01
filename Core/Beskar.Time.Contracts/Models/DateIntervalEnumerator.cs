using System.Collections;

namespace Beskar.Time.Contracts.Models;

/// <summary>
/// Allocation-free struct enumerator iterating day-by-day over an inclusive <see cref="DateInterval"/>.
/// </summary>
public struct DateIntervalEnumerator : IEnumerator<LocalDate>
{
   private readonly int _startDay;
   private readonly int _endDay;
   private int _currentDay;

   internal DateIntervalEnumerator(LocalDate start, LocalDate end)
   {
      _startDay = start.DayNumber;
      _endDay = end.DayNumber;
      _currentDay = _startDay - 1;
   }

   /// <inheritdoc />
   public readonly LocalDate Current
   {
      get
      {
         if (_currentDay < _startDay || _currentDay > _endDay)
         {
            throw new InvalidOperationException("Enumeration has not started or has already finished.");
         }

         return new LocalDate(_currentDay);
      }
   }

   readonly object IEnumerator.Current => Current;

   /// <inheritdoc />
   public bool MoveNext()
   {
      if (_currentDay >= _endDay)
      {
         _currentDay = _endDay + 1;
         return false;
      }

      _currentDay++;
      return true;
   }

   /// <inheritdoc />
   public void Reset() => _currentDay = _startDay - 1;

   /// <inheritdoc />
   public readonly void Dispose()
   {
   }
}
