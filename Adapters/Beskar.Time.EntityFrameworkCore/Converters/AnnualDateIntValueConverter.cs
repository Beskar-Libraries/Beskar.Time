using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="AnnualDate"/> as a sortable <c>MMDD</c> integer.
/// </summary>
public sealed class AnnualDateIntValueConverter : ValueConverter<AnnualDate, int>
{
   /// <summary>Initializes a new <see cref="AnnualDateIntValueConverter"/>.</summary>
   public AnnualDateIntValueConverter()
      : base(
         ad => ad.ToMonthDayInt(),
         raw => AnnualDate.FromMonthDayInt(raw))
   {
   }
}
