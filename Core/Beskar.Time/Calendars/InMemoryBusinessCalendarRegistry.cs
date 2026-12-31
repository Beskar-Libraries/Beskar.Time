using System.Collections.Concurrent;
using Beskar.Time.Contracts.Interfaces;

namespace Beskar.Time.Calendars;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="IBusinessCalendarRegistry"/> pre-seeded with standard calendars.
/// </summary>
public sealed class InMemoryBusinessCalendarRegistry : IBusinessCalendarRegistry
{
   private readonly ConcurrentDictionary<string, IBusinessCalendar> _calendars = new(StringComparer.OrdinalIgnoreCase);

   /// <summary>Initializes a new <see cref="InMemoryBusinessCalendarRegistry"/> optionally pre-seeded with built-in calendars.</summary>
   public InMemoryBusinessCalendarRegistry(bool registerDefaults = true)
   {
      if (registerDefaults)
      {
         Register(BusinessCalendars.IsoWeekdays);
         Register(BusinessCalendars.Target2);
         Register(BusinessCalendars.GermanyNational);
         Register(BusinessCalendars.UnitedStatesFederal);
      }
   }

   /// <inheritdoc />
   public void Register(IBusinessCalendar calendar)
   {
      ArgumentNullException.ThrowIfNull(calendar);
      _calendars[calendar.Name] = calendar;
   }

   /// <inheritdoc />
   public bool TryGet(string name, out IBusinessCalendar? calendar)
   {
      if (string.IsNullOrWhiteSpace(name))
      {
         calendar = null;
         return false;
      }

      return _calendars.TryGetValue(name, out calendar);
   }

   /// <inheritdoc />
   public IBusinessCalendar GetRequired(string name)
   {
      if (TryGet(name, out var calendar) && calendar is not null)
      {
         return calendar;
      }

      throw new KeyNotFoundException($"Business calendar '{name}' is not registered.");
   }
}
