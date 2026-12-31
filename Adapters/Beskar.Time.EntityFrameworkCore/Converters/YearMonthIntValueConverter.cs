using Beskar.Time.Contracts.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="YearMonth"/> as a sortable <c>YYYYMM</c> integer.
/// </summary>
public sealed class YearMonthIntValueConverter : ValueConverter<YearMonth, int>
{
   /// <summary>Initializes a new <see cref="YearMonthIntValueConverter"/>.</summary>
   public YearMonthIntValueConverter()
      : base(
         ym => ym.ToYearMonthInt(),
         raw => YearMonth.FromYearMonthInt(raw))
   {
   }
}
