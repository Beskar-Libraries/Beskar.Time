using System.Globalization;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Formatting;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Beskar.Time.EntityFrameworkCore.Converters;

/// <summary>
/// EF Core value converter storing <see cref="ZonedDateTime"/> as canonical RFC 9557 IXDTF strings (<c>yyyy-MM-ddTHH:mm:ss+HH:mm[ZoneId]</c>).
/// </summary>
public sealed class ZonedDateTimeStringValueConverter : ValueConverter<ZonedDateTime, string>
{
   /// <summary>Initializes a new <see cref="ZonedDateTimeStringValueConverter"/> using the default time zone provider.</summary>
   public ZonedDateTimeStringValueConverter()
      : this(null)
   {
   }

   /// <summary>Initializes a new <see cref="ZonedDateTimeStringValueConverter"/> using an optional explicit <see cref="ITimeZoneProvider"/>.</summary>
   public ZonedDateTimeStringValueConverter(ITimeZoneProvider? provider)
      : base(
         value => value.ToString("G", CultureInfo.InvariantCulture),
         text => ZonedDateTimeFormat.Parse(text, provider))
   {
   }
}
