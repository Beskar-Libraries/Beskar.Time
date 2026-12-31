using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="LocalDateTime"/> as a <see cref="DateTimeKind.Unspecified"/> <see cref="DateTime"/>.
/// </summary>
public sealed class LocalDateTimeDateTimeValueConverter : ValueConverter<LocalDateTime, DateTime>
{
   /// <summary>Initializes a new <see cref="LocalDateTimeDateTimeValueConverter"/>.</summary>
   public LocalDateTimeDateTimeValueConverter()
      : base(
         value => value.ToDateTimeUnspecified(),
         dt => LocalDateTime.FromDateTime(dt))
   {
   }
}
