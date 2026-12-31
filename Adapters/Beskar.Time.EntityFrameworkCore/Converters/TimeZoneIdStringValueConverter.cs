using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="TimeZoneId"/> as a canonical string.
/// </summary>
public sealed class TimeZoneIdStringValueConverter : ValueConverter<TimeZoneId, string>
{
   /// <summary>Initializes a new <see cref="TimeZoneIdStringValueConverter"/>.</summary>
   public TimeZoneIdStringValueConverter()
      : base(
         id => id.Value,
         text => new TimeZoneId(text))
   {
   }
}
