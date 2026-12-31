using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="LocalTime"/> as BCL <see cref="TimeOnly"/>.
/// </summary>
public sealed class LocalTimeTimeOnlyValueConverter : ValueConverter<LocalTime, TimeOnly>
{
   /// <summary>Initializes a new <see cref="LocalTimeTimeOnlyValueConverter"/>.</summary>
   public LocalTimeTimeOnlyValueConverter()
      : base(
         time => time.ToTimeOnly(),
         timeOnly => LocalTime.FromTimeOnly(timeOnly))
   {
   }
}
