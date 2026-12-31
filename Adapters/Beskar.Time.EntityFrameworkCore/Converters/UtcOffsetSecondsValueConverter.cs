using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="UtcOffset"/> as signed total seconds.
/// </summary>
public sealed class UtcOffsetSecondsValueConverter : ValueConverter<UtcOffset, int>
{
   /// <summary>Initializes a new <see cref="UtcOffsetSecondsValueConverter"/>.</summary>
   public UtcOffsetSecondsValueConverter()
      : base(
         offset => offset.TotalSeconds,
         seconds => UtcOffset.FromSeconds(seconds))
   {
   }
}
