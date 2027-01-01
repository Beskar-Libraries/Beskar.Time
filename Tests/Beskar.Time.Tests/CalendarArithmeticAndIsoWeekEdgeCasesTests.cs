using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Tests;

public sealed class CalendarArithmeticAndIsoWeekEdgeCasesTests
{
   [Test]
   public async Task IsoWeekNumberingRoundtripsAcrossEighteenYearsIncludingFiftyThreeWeekYearsAndBoundaries()
   {
      int[] fiftyThreeWeekYears = [2004, 2009, 2015, 2020, 2026, 2032];
      int[] fiftyTwoWeekYears = [2021, 2022, 2023, 2024, 2025, 2027];

      for (var i = 0; i < fiftyThreeWeekYears.Length; i++)
      {
         await Assert.That(IsoCalendarMath.GetIsoWeeksInYear(fiftyThreeWeekYears[i])).IsEqualTo(53);
      }

      for (var i = 0; i < fiftyTwoWeekYears.Length; i++)
      {
         await Assert.That(IsoCalendarMath.GetIsoWeeksInYear(fiftyTwoWeekYears[i])).IsEqualTo(52);
      }

      var dec30Of2024 = new LocalDate(2024, 12, 30);
      await Assert.That(dec30Of2024.IsoWeekYear).IsEqualTo(2025);
      await Assert.That(dec30Of2024.IsoWeekOfYear).IsEqualTo(1);
      await Assert.That(dec30Of2024.DayOfWeek).IsEqualTo(IsoDayOfWeek.Monday);

      var jan1Of2021 = new LocalDate(2021, 1, 1);
      await Assert.That(jan1Of2021.IsoWeekYear).IsEqualTo(2020);
      await Assert.That(jan1Of2021.IsoWeekOfYear).IsEqualTo(53);

      var jan3Of2027 = new LocalDate(2027, 1, 3);
      await Assert.That(jan3Of2027.IsoWeekYear).IsEqualTo(2026);
      await Assert.That(jan3Of2027.IsoWeekOfYear).IsEqualTo(53);
      await Assert.That(jan3Of2027.DayOfWeek).IsEqualTo(IsoDayOfWeek.Sunday);

      var sweep = new DateInterval(new LocalDate(2018, 1, 1), new LocalDate(2035, 12, 31));
      var checkedCount = 0;

      foreach (var date in sweep)
      {
         var roundtripped = LocalDate.FromIsoWeek(date.IsoWeekYear, date.IsoWeekOfYear, date.DayOfWeek);

         if (roundtripped != date)
         {
            throw new InvalidOperationException($"ISO week roundtrip failed on {date}.");
         }

         checkedCount++;
      }

      await Assert.That(checkedCount).IsEqualTo(6_574);
   }

   [Test]
   public async Task MonthEndClampingNegativeOffsetsLeapDayAgeAndExtremeEasterDatesMatchSpecifications()
   {
      var jan31Leap = new LocalDate(2024, 1, 31);
      await Assert.That(jan31Leap.PlusMonths(1)).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(jan31Leap.PlusMonths(2)).IsEqualTo(new LocalDate(2024, 3, 31));
      await Assert.That(jan31Leap.PlusMonths(1).PlusMonths(1)).IsEqualTo(new LocalDate(2024, 3, 29));

      await Assert.That(new LocalDate(2024, 3, 31).PlusMonths(-1)).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(new LocalDate(2023, 3, 31).PlusMonths(-1)).IsEqualTo(new LocalDate(2023, 2, 28));
      await Assert.That(new LocalDate(2024, 5, 31).PlusMonths(-1)).IsEqualTo(new LocalDate(2024, 4, 30));

      var feb29Of2024 = new LocalDate(2024, 2, 29);
      await Assert.That(feb29Of2024.PlusYears(-4)).IsEqualTo(new LocalDate(2020, 2, 29));
      await Assert.That(feb29Of2024.PlusYears(-24)).IsEqualTo(new LocalDate(2000, 2, 29));
      await Assert.That(feb29Of2024.PlusYears(-124)).IsEqualTo(new LocalDate(1900, 2, 28));

      var leapBirth = new LocalDate(2000, 2, 29);
      await Assert.That(leapBirth.AgeAt(new LocalDate(2025, 2, 28))).IsEqualTo(24);
      await Assert.That(leapBirth.AgeAt(new LocalDate(2025, 3, 1))).IsEqualTo(25);
      await Assert.That(leapBirth.AgeAt(new LocalDate(2024, 2, 28))).IsEqualTo(23);
      await Assert.That(leapBirth.AgeAt(new LocalDate(2024, 2, 29))).IsEqualTo(24);
      await Assert.That(leapBirth.AgeAt(new LocalDate(1999, 1, 1))).IsEqualTo(-2);

      await Assert.That(LocalDate.EasterSunday(1818)).IsEqualTo(new LocalDate(1818, 3, 22));
      await Assert.That(LocalDate.EasterSunday(1900)).IsEqualTo(new LocalDate(1900, 4, 15));
      await Assert.That(LocalDate.EasterSunday(1943)).IsEqualTo(new LocalDate(1943, 4, 25));
      await Assert.That(LocalDate.EasterSunday(2000)).IsEqualTo(new LocalDate(2000, 4, 23));
      await Assert.That(LocalDate.EasterSunday(2038)).IsEqualTo(new LocalDate(2038, 4, 25));
      await Assert.That(LocalDate.EasterSunday(2100)).IsEqualTo(new LocalDate(2100, 3, 28));
      await Assert.That(LocalDate.EasterSunday(2285)).IsEqualTo(new LocalDate(2285, 3, 22));

      await Assert.That(LocalDate.NthDayOfWeekInMonth(2026, 5, IsoDayOfWeek.Friday, 5)).IsEqualTo(new LocalDate(2026, 5, 29));
      await Assert.That(LocalDate.NthDayOfWeekInMonth(2026, 5, IsoDayOfWeek.Friday, -5)).IsEqualTo(new LocalDate(2026, 5, 1));
      await Assert.That(() => LocalDate.NthDayOfWeekInMonth(2026, 5, IsoDayOfWeek.Monday, 5)).ThrowsExactly<ArgumentOutOfRangeException>();
   }
}
