using Beskar.Time.Contracts.Interfaces;

namespace Beskar.Time.Contracts.Exceptions;

/// <summary>
/// Exception thrown when a requested time zone identifier cannot be resolved by an <see cref="ITimeZoneProvider"/>.
/// </summary>
public sealed class BeskarTimeZoneNotFoundException : Exception
{
   /// <summary>Gets the unrecognized time zone identifier.</summary>
   public string TimeZoneId { get; }

   /// <summary>Initializes a new <see cref="BeskarTimeZoneNotFoundException"/>.</summary>
   public BeskarTimeZoneNotFoundException(string timeZoneId)
      : base($"Time zone '{timeZoneId}' was not found.")
   {
      TimeZoneId = timeZoneId;
   }

   /// <summary>Initializes a new <see cref="BeskarTimeZoneNotFoundException"/> with a custom message.</summary>
   public BeskarTimeZoneNotFoundException(string timeZoneId, string message)
      : base(message)
   {
      TimeZoneId = timeZoneId;
   }
}
