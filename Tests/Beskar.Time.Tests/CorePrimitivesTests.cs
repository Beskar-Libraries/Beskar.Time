using System.Globalization;
using System.Runtime.CompilerServices;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Extensions;

namespace Beskar.Time.Tests;

public sealed class CorePrimitivesTests
{
   [Test]
   public async Task CoreValueTypesAreBlittableAndCompact()
   {
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<Instant>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<Duration>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<LocalDate>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<LocalTime>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<LocalDateTime>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<UtcOffset>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<OffsetDateTime>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<OffsetDate>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<OffsetTime>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<YearMonth>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<AnnualDate>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<DateInterval>()).IsFalse();
      await Assert.That(RuntimeHelpers.IsReferenceOrContainsReferences<MonotonicTimestamp>()).IsFalse();

      await Assert.That(Unsafe.SizeOf<Instant>()).IsEqualTo(16);
      await Assert.That(Unsafe.SizeOf<Duration>()).IsEqualTo(16);
      await Assert.That(Unsafe.SizeOf<LocalDate>()).IsEqualTo(4);
      await Assert.That(Unsafe.SizeOf<LocalTime>()).IsEqualTo(8);
      await Assert.That(Unsafe.SizeOf<UtcOffset>()).IsEqualTo(4);
      await Assert.That(Unsafe.SizeOf<OffsetDateTime>()).IsEqualTo(16);
      await Assert.That(Unsafe.SizeOf<YearMonth>()).IsEqualTo(4);
      await Assert.That(Unsafe.SizeOf<AnnualDate>()).IsEqualTo(2);
      await Assert.That(Unsafe.SizeOf<DateInterval>()).IsEqualTo(8);
   }

   [Test]
   public async Task InstantHandlesNanosecondsAndUnixEpochBounds()
   {
      var epoch = default(Instant);
      await Assert.That(epoch).IsEqualTo(Instant.UnixEpoch);
      await Assert.That(epoch.ToUnixTimeSeconds()).IsEqualTo(0L);
      await Assert.That(epoch.ToUnixTimeNanoseconds()).IsEqualTo((Int128)0);

      var exact = Instant.FromUtc(2026, 12, 31, 23, 59, 59, 987, 654, 321);
      var plusOneNano = exact.Plus(Duration.Epsilon);
      await Assert.That(plusOneNano).IsEqualTo(Instant.FromUtc(2026, 12, 31, 23, 59, 59, 987, 654, 322));
      await Assert.That(plusOneNano - exact).IsEqualTo(Duration.Epsilon);

      var preEpoch = Instant.FromUnixTimeSeconds(-1);
      await Assert.That(preEpoch).IsEqualTo(Instant.FromUtc(1969, 12, 31, 23, 59, 59));
      await Assert.That(preEpoch.ToUnixTimeSeconds()).IsEqualTo(-1L);

      var overflow = Instant.MaxValue.TryPlus(Duration.Epsilon);
      await Assert.That(overflow.Failed).IsTrue();
      await Assert.That(overflow.Error.Code).IsEqualTo(TimeErrorCode.Overflow);

      var underflow = Instant.MinValue.TryMinus(Duration.Epsilon);
      await Assert.That(underflow.Failed).IsTrue();
      await Assert.That(underflow.Error.Code).IsEqualTo(TimeErrorCode.Overflow);
   }

   [Test]
   public async Task InstantBucketingFloorsAndCeilingsAccurately()
   {
      var instant = Instant.FromUtc(2026, 6, 15, 14, 17, 42, 500);
      var floored = instant.FloorTo(15.Minutes());
      var ceiled = instant.CeilingTo(15.Minutes());
      var exact = Instant.FromUtc(2026, 6, 15, 14, 15, 0);

      await Assert.That(floored).IsEqualTo(Instant.FromUtc(2026, 6, 15, 14, 15, 0));
      await Assert.That(ceiled).IsEqualTo(Instant.FromUtc(2026, 6, 15, 14, 30, 0));
      await Assert.That(exact.CeilingTo(15.Minutes())).IsEqualTo(exact);
   }

   [Test]
   public async Task DurationArithmeticHandlesNegativeValuesAndOverflowSafely()
   {
      var a = Duration.FromMinutes(-90);
      var b = 2.Hours();
      var sum = a + b;
      var diff = a - Duration.FromMinutes(-30);

      await Assert.That(sum).IsEqualTo(30.Minutes());
      await Assert.That(diff).IsEqualTo(Duration.FromHours(-1));
      await Assert.That(a.Hours).IsEqualTo(-1);
      await Assert.That(a.Minutes).IsEqualTo(-30);
      await Assert.That((-a).TotalMinutes).IsEqualTo(90.0);

      var minNegate = Duration.MinValue.TryNegate();
      await Assert.That(minNegate.Failed).IsTrue();
      await Assert.That(minNegate.Error.Code).IsEqualTo(TimeErrorCode.Overflow);

      var divZero = b.TryDivide(0);
      await Assert.That(divZero.Failed).IsTrue();
      await Assert.That(divZero.Error.Code).IsEqualTo(TimeErrorCode.DivisionByZero);
   }

   [Test]
   public async Task LocalDateCalendarMathMatchesIsoRulesAcrossLeapYearsAndIsoWeeks()
   {
      await Assert.That(IsoCalendarMath.IsLeapYear(1900)).IsFalse();
      await Assert.That(IsoCalendarMath.IsLeapYear(2000)).IsTrue();
      await Assert.That(IsoCalendarMath.IsLeapYear(2024)).IsTrue();
      await Assert.That(IsoCalendarMath.IsLeapYear(2100)).IsFalse();

      await Assert.That(LocalDate.MinValue.DayNumber).IsEqualTo(DateOnly.MinValue.DayNumber);
      await Assert.That(LocalDate.MaxValue.DayNumber).IsEqualTo(DateOnly.MaxValue.DayNumber);
      await Assert.That(LocalDate.UnixEpoch.DayNumber).IsEqualTo(new DateOnly(1970, 1, 1).DayNumber);

      var leapDay = new LocalDate(2024, 2, 29);
      await Assert.That(leapDay.PlusYears(1)).IsEqualTo(new LocalDate(2025, 2, 28));
      await Assert.That(new LocalDate(2024, 1, 31).PlusMonths(1)).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(new LocalDate(2023, 1, 31).PlusMonths(1)).IsEqualTo(new LocalDate(2023, 2, 28));

      var dec31Of2026 = new LocalDate(2026, 12, 31);
      await Assert.That(dec31Of2026.DayOfWeek).IsEqualTo(IsoDayOfWeek.Thursday);
      await Assert.That(dec31Of2026.IsoWeekYear).IsEqualTo(2026);
      await Assert.That(dec31Of2026.IsoWeekOfYear).IsEqualTo(53);
      await Assert.That(LocalDate.FromIsoWeek(2026, 53, IsoDayOfWeek.Thursday)).IsEqualTo(dec31Of2026);

      var jan1Of2023 = new LocalDate(2023, 1, 1);
      await Assert.That(jan1Of2023.IsoWeekYear).IsEqualTo(2022);
      await Assert.That(jan1Of2023.IsoWeekOfYear).IsEqualTo(52);

      await Assert.That(LocalDate.EasterSunday(2024)).IsEqualTo(new LocalDate(2024, 3, 31));
      await Assert.That(LocalDate.EasterSunday(2025)).IsEqualTo(new LocalDate(2025, 4, 20));
      await Assert.That(LocalDate.EasterSunday(2026)).IsEqualTo(new LocalDate(2026, 4, 5));
      await Assert.That(LocalDate.EasterSunday(2027)).IsEqualTo(new LocalDate(2027, 3, 28));
   }

   [Test]
   public async Task LocalDateHelpersQuarterWeekdaysAgeAndNthWeekdayWorkCorrectly()
   {
      var date = new LocalDate(2026, 5, 14);
      await Assert.That(date.Quarter).IsEqualTo(2);
      await Assert.That(date.StartOfQuarter()).IsEqualTo(new LocalDate(2026, 4, 1));
      await Assert.That(date.EndOfQuarter()).IsEqualTo(new LocalDate(2026, 6, 30));
      await Assert.That(date.StartOfMonth()).IsEqualTo(new LocalDate(2026, 5, 1));
      await Assert.That(date.EndOfMonth()).IsEqualTo(new LocalDate(2026, 5, 31));

      await Assert.That(date.Next(IsoDayOfWeek.Thursday)).IsEqualTo(new LocalDate(2026, 5, 21));
      await Assert.That(date.OnOrAfter(IsoDayOfWeek.Thursday)).IsEqualTo(date);
      await Assert.That(date.Previous(IsoDayOfWeek.Monday)).IsEqualTo(new LocalDate(2026, 5, 11));

      await Assert.That(LocalDate.NthDayOfWeekInMonth(2026, 11, IsoDayOfWeek.Thursday, 4)).IsEqualTo(new LocalDate(2026, 11, 26));
      await Assert.That(LocalDate.NthDayOfWeekInMonth(2026, 5, IsoDayOfWeek.Monday, -1)).IsEqualTo(new LocalDate(2026, 5, 25));

      var birthDate = new LocalDate(2000, 6, 15);
      await Assert.That(birthDate.AgeAt(new LocalDate(2026, 6, 14))).IsEqualTo(25);
      await Assert.That(birthDate.AgeAt(new LocalDate(2026, 6, 15))).IsEqualTo(26);
   }

   [Test]
   public async Task OffsetDateTimePreservesEqualityDistinctFromInstantEquality()
   {
      var berlinTime = new LocalDateTime(2026, 12, 31, 18, 0).WithOffset(UtcOffset.FromHours(1));
      var utcTime = new LocalDateTime(2026, 12, 31, 17, 0).WithOffset(UtcOffset.Zero);

      await Assert.That(berlinTime == utcTime).IsFalse();
      await Assert.That(berlinTime.ToInstant()).IsEqualTo(utcTime.ToInstant());
      await Assert.That(OffsetDateTime.InstantComparer.Equals(berlinTime, utcTime)).IsTrue();
      await Assert.That(berlinTime.WithOffset(UtcOffset.Zero)).IsEqualTo(utcTime);
   }

   [Test]
   public async Task YearMonthAndAnnualDateSupportCalendarOperations()
   {
      var ym = new YearMonth(2024, 2);
      await Assert.That(ym.DaysInMonth).IsEqualTo(29);
      await Assert.That(ym.PlusMonths(12).DaysInMonth).IsEqualTo(28);
      await Assert.That(ym.ToYearMonthInt()).IsEqualTo(202402);
      await Assert.That(YearMonth.FromYearMonthInt(202402)).IsEqualTo(ym);

      var leapAnnual = new AnnualDate(2, 29);
      await Assert.That(leapAnnual.IsValidYear(2024)).IsTrue();
      await Assert.That(leapAnnual.IsValidYear(2025)).IsFalse();
      await Assert.That(leapAnnual.InYear(2024)).IsEqualTo(new LocalDate(2024, 2, 29));
      await Assert.That(leapAnnual.InYearClamped(2025)).IsEqualTo(new LocalDate(2025, 2, 28));
      await Assert.That(leapAnnual.ToString("G", CultureInfo.InvariantCulture)).IsEqualTo("--02-29");
   }

   [Test]
   public async Task BclInteropExtensionsRoundtripCleanly()
   {
      var dto = new DateTimeOffset(2026, 7, 4, 15, 30, 45, TimeSpan.FromHours(-4));
      var odt = dto.ToOffsetDateTime();
      var inst = dto.ToInstant();

      await Assert.That(odt.ToDateTimeOffset()).IsEqualTo(dto);
      await Assert.That(inst.ToDateTimeOffset()).IsEqualTo(dto.ToUniversalTime());

      var dOnly = new DateOnly(2026, 12, 31);
      var tOnly = new TimeOnly(18, 41, 34, 123);
      var ts = TimeSpan.FromMinutes(95);

      await Assert.That(dOnly.ToLocalDate().ToDateOnly()).IsEqualTo(dOnly);
      await Assert.That(tOnly.ToLocalTime().ToTimeOnly()).IsEqualTo(tOnly);
      await Assert.That(ts.ToDuration().ToTimeSpan()).IsEqualTo(ts);
   }
}
