using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="LocalDate"/> as BCL <see cref="DateOnly"/>.
/// </summary>
public sealed class LocalDateDateOnlyValueConverter : ValueConverter<LocalDate, DateOnly>
{
   /// <summary>Initializes a new <see cref="LocalDateDateOnlyValueConverter"/>.</summary>
   public LocalDateDateOnlyValueConverter()
      : base(
         date => date.ToDateOnly(),
         dateOnly => LocalDate.FromDateOnly(dateOnly))
   {
   }
}
