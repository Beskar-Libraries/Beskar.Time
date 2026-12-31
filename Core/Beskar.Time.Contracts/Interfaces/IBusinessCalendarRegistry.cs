namespace Beskar.Time.Contracts.Interfaces;

/// <summary>
/// Thread-safe registry of named <see cref="IBusinessCalendar"/> instances.
/// </summary>
public interface IBusinessCalendarRegistry
{
   /// <summary>Registers or replaces a named business calendar.</summary>
   public void Register(IBusinessCalendar calendar);

   /// <summary>Attempts to retrieve a business calendar by name.</summary>
   public bool TryGet(string name, out IBusinessCalendar? calendar);

   /// <summary>Retrieves a business calendar by name or throws <see cref="KeyNotFoundException"/>.</summary>
   public IBusinessCalendar GetRequired(string name);
}
