using System.Globalization;
using System.Numerics;
using Beskar.Memory.Results;
using Beskar.Time.Contracts.Calendar;
using Beskar.Time.Contracts.Enums;
using Beskar.Time.Contracts.Models;

namespace Beskar.Time.Scheduling;

/// <summary>
/// Allocation-free 5-field and 6-field Cron schedule with bitmask field matching and DST-safe <see cref="ZonedDateTime"/> occurrence evaluation.
/// </summary>
public sealed class CronSchedule
{
   private const ulong AllSecondsOrMinutesMask = (1UL << 60) - 1UL;
   private const uint AllHoursMask = (1U << 24) - 1U;
   private const uint AllDaysOfMonthMask = 0xFFFFFFFEU;
   private const ushort AllMonthsMask = 0x1FFE;
   private const byte AllDaysOfWeekMask = 0x7F;

   private readonly ulong _secondsMask;
   private readonly ulong _minutesMask;
   private readonly uint _hoursMask;
   private readonly uint _daysOfMonthMask;
   private readonly ushort _monthsMask;
   private readonly byte _daysOfWeekMask;
   private readonly bool _lastDayOfMonth;
   private readonly bool _dayOfMonthWildcard;
   private readonly bool _dayOfWeekWildcard;

   /// <summary>Gets the normalized expression text used to construct this schedule.</summary>
   public string Expression { get; }

   /// <summary>Gets whether this schedule was parsed with an explicit seconds field (6-field syntax).</summary>
   public bool HasSecondsField { get; }

   private CronSchedule(
      string expression,
      bool hasSecondsField,
      ulong secondsMask,
      ulong minutesMask,
      uint hoursMask,
      uint daysOfMonthMask,
      ushort monthsMask,
      byte daysOfWeekMask,
      bool lastDayOfMonth,
      bool dayOfMonthWildcard,
      bool dayOfWeekWildcard)
   {
      Expression = expression;
      HasSecondsField = hasSecondsField;
      _secondsMask = secondsMask;
      _minutesMask = minutesMask;
      _hoursMask = hoursMask;
      _daysOfMonthMask = daysOfMonthMask;
      _monthsMask = monthsMask;
      _daysOfWeekMask = daysOfWeekMask;
      _lastDayOfMonth = lastDayOfMonth;
      _dayOfMonthWildcard = dayOfMonthWildcard;
      _dayOfWeekWildcard = dayOfWeekWildcard;
   }

   /// <summary>Parses a 5-field (<c>min hour dom month dow</c>) or 6-field (<c>sec min hour dom month dow</c>) Cron expression.</summary>
   public static CronSchedule Parse(ReadOnlySpan<char> expression)
   {
      var result = TryParse(expression);

      if (result.HasValue)
      {
         return result.Success;
      }

      throw new FormatException(result.Error.Message);
   }

   /// <summary>Attempts to parse a 5-field or 6-field Cron expression without throwing.</summary>
   public static Result<CronSchedule, TimeError> TryParse(ReadOnlySpan<char> expression)
   {
      var trimmed = expression.Trim();

      if (trimmed.IsEmpty || trimmed.Length > 256)
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Cron expression is empty or exceeds 256 characters."));
      }

      if (trimmed[0] == '@')
      {
         if (trimmed.Equals("@yearly".AsSpan(), StringComparison.OrdinalIgnoreCase)
             || trimmed.Equals("@annually".AsSpan(), StringComparison.OrdinalIgnoreCase))
         {
            return TryParse("0 0 1 1 *".AsSpan());
         }

         if (trimmed.Equals("@monthly".AsSpan(), StringComparison.OrdinalIgnoreCase))
         {
            return TryParse("0 0 1 * *".AsSpan());
         }

         if (trimmed.Equals("@weekly".AsSpan(), StringComparison.OrdinalIgnoreCase))
         {
            return TryParse("0 0 * * SUN".AsSpan());
         }

         if (trimmed.Equals("@daily".AsSpan(), StringComparison.OrdinalIgnoreCase)
             || trimmed.Equals("@midnight".AsSpan(), StringComparison.OrdinalIgnoreCase))
         {
            return TryParse("0 0 * * *".AsSpan());
         }

         if (trimmed.Equals("@hourly".AsSpan(), StringComparison.OrdinalIgnoreCase))
         {
            return TryParse("0 * * * *".AsSpan());
         }

         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Unknown Cron macro."));
      }

      Span<Range> fieldRanges = stackalloc Range[7];
      var fieldCount = SplitWhitespace(trimmed, fieldRanges);

      if (fieldCount is not (5 or 6))
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Cron expression must contain exactly 5 or 6 whitespace-separated fields."));
      }

      var hasSeconds = fieldCount == 6;
      var offset = hasSeconds ? 1 : 0;

      ulong secondsMask = 1UL;

      if (hasSeconds && !TryParseNumericField(trimmed[fieldRanges[0]], 0, 59, out secondsMask))
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Invalid seconds field in Cron expression."));
      }

      if (!TryParseNumericField(trimmed[fieldRanges[offset]], 0, 59, out var minutesMask))
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Invalid minutes field in Cron expression."));
      }

      if (!TryParseNumericField(trimmed[fieldRanges[offset + 1]], 0, 23, out var hoursMask64))
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Invalid hours field in Cron expression."));
      }

      var domField = trimmed[fieldRanges[offset + 2]];
      var domWildcard = domField.Length == 1 && (domField[0] == '*' || domField[0] == '?');

      if (!TryParseDayOfMonthField(domField, out var domMask, out var lastDayOfMonth))
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Invalid day-of-month field in Cron expression."));
      }

      if (!TryParseMonthField(trimmed[fieldRanges[offset + 3]], out var monthsMask))
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Invalid month field in Cron expression."));
      }

      var dowField = trimmed[fieldRanges[offset + 4]];
      var dowWildcard = dowField.Length == 1 && (dowField[0] == '*' || dowField[0] == '?');

      if (!TryParseDayOfWeekField(dowField, out var dowMask))
      {
         return new Result<CronSchedule, TimeError>(TimeError.InvalidCronExpression("Invalid day-of-week field in Cron expression."));
      }

      return new Result<CronSchedule, TimeError>(new CronSchedule(
         new string(trimmed),
         hasSeconds,
         secondsMask,
         minutesMask,
         (uint)hoursMask64,
         domMask,
         monthsMask,
         dowMask,
         lastDayOfMonth,
         domWildcard,
         dowWildcard));
   }

   /// <summary>Returns the next occurrence strictly after <paramref name="after"/> in its <see cref="DateTimeZone"/>, or <see langword="null"/> if none exists.</summary>
   public ZonedDateTime? GetNextOccurrence(
      ZonedDateTime after,
      TransitionResolveMode resolveMode = TransitionResolveMode.Lenient,
      int maxSearchYears = 8)
   {
      var afterInstant = after.ToInstant();
      var zone = after.Zone;
      var maxYear = (int)Math.Min(TimeConstants.MaxYear, (long)after.Year + Math.Max(1, maxSearchYears));

      var maxCandidateLocal = new LocalDateTime(TimeConstants.MaxYear, 12, 31, 23, 59, 59);
      var currentMapping = zone.MapLocal(after.LocalDateTime);
      var rewindToOverlapStart = currentMapping.Kind == LocalMappingKind.Ambiguous
         && after.Offset == currentMapping.EarlierInterval.WallOffset
         && resolveMode is TransitionResolveMode.ReturnLater or TransitionResolveMode.ReturnEndOfIntervalBefore
         && currentMapping.LaterInterval.Start.HasValue;

      LocalDateTime candidateLocal;

      if (rewindToOverlapStart)
      {
         candidateLocal = currentMapping.LaterInterval.IsoLocalStart;
      }
      else
      {
         var truncated = new LocalDateTime(
            after.LocalDateTime.Date,
            new LocalTime(after.LocalDateTime.Hour, after.LocalDateTime.Minute, after.LocalDateTime.Second));

         if (truncated >= maxCandidateLocal)
         {
            return null;
         }

         candidateLocal = truncated.PlusSeconds(1);
      }

      var year = candidateLocal.Year;
      var month = candidateLocal.Month;
      var day = candidateLocal.Day;
      var hour = candidateLocal.Hour;
      var minute = candidateLocal.Minute;
      var second = candidateLocal.Second;

      while (year <= maxYear)
      {
         if (!TryFindNextBit(_monthsMask, month, 12, out var nextMonth))
         {
            year++;
            month = 1;
            day = 1;
            hour = 0;
            minute = 0;
            second = 0;
            continue;
         }

         if (nextMonth != month)
         {
            month = nextMonth;
            day = 1;
            hour = 0;
            minute = 0;
            second = 0;
         }

         var daysInMonth = IsoCalendarMath.DaysInMonth(year, month);

         if (day > daysInMonth)
         {
            month++;

            if (month > 12)
            {
               year++;
               month = 1;
            }

            day = 1;
            hour = 0;
            minute = 0;
            second = 0;
            continue;
         }

         var date = new LocalDate(year, month, day);

         if (!MatchesDate(date, daysInMonth))
         {
            day++;
            hour = 0;
            minute = 0;
            second = 0;
            continue;
         }

         if (!TryFindNextBit(_hoursMask, hour, 23, out var nextHour))
         {
            day++;
            hour = 0;
            minute = 0;
            second = 0;
            continue;
         }

         if (nextHour != hour)
         {
            hour = nextHour;
            minute = 0;
            second = 0;
         }

         if (!TryFindNextBit(_minutesMask, minute, 59, out var nextMinute))
         {
            hour++;
            minute = 0;
            second = 0;
            continue;
         }

         if (nextMinute != minute)
         {
            minute = nextMinute;
            second = 0;
         }

         if (!TryFindNextBit(_secondsMask, second, 59, out var nextSecond))
         {
            minute++;
            second = 0;
            continue;
         }

         second = nextSecond;
         var matchLocal = new LocalDateTime(date, new LocalTime(hour, minute, second));
         var resolved = zone.MapLocal(matchLocal).TryResolve(resolveMode);

         if (resolved.HasValue && resolved.Success.ToInstant() > afterInstant)
         {
            return resolved.Success;
         }

         if (resolved.Failed && resolved.Error.Code == TimeErrorCode.OutOfRange && date.Year == TimeConstants.MaxYear)
         {
            return null;
         }

         second++;

         if (second >= 60)
         {
            second = 0;
            minute++;
         }
      }

      return null;
   }

   /// <summary>Returns the next occurrence strictly after <paramref name="afterInstant"/> evaluated in <paramref name="zone"/>.</summary>
   public ZonedDateTime? GetNextOccurrence(
      Instant afterInstant,
      DateTimeZone zone,
      TransitionResolveMode resolveMode = TransitionResolveMode.Lenient,
      int maxSearchYears = 8)
   {
      ArgumentNullException.ThrowIfNull(zone);
      return GetNextOccurrence(afterInstant.InZone(zone), resolveMode, maxSearchYears);
   }

   /// <summary>Enumerates up to <paramref name="maxCount"/> future occurrences strictly after <paramref name="after"/>.</summary>
   public IEnumerable<ZonedDateTime> EnumerateOccurrences(
      ZonedDateTime after,
      int maxCount,
      TransitionResolveMode resolveMode = TransitionResolveMode.Lenient)
   {
      if (maxCount < 0)
      {
         throw new ArgumentOutOfRangeException(nameof(maxCount));
      }

      var cursor = after;

      for (var i = 0; i < maxCount; i++)
      {
         var next = GetNextOccurrence(cursor, resolveMode);

         if (!next.HasValue)
         {
            yield break;
         }

         yield return next.Value;
         cursor = next.Value;
      }
   }

   private bool MatchesDate(LocalDate date, int daysInMonth)
   {
      var domMatch = ((_daysOfMonthMask & (1U << date.Day)) != 0)
         || (_lastDayOfMonth && date.Day == daysInMonth);

      var dowBit = (byte)(1 << ((int)date.DayOfWeek - 1));
      var dowMatch = (_daysOfWeekMask & dowBit) != 0;

      if (_dayOfMonthWildcard && _dayOfWeekWildcard)
      {
         return true;
      }

      if (_dayOfMonthWildcard)
      {
         return dowMatch;
      }

      if (_dayOfWeekWildcard)
      {
         return domMatch;
      }

      return domMatch || dowMatch;
   }

   private static bool TryFindNextBit(ulong mask, int startBit, int maxBit, out int bit)
   {
      if (startBit > maxBit)
      {
         bit = 0;
         return false;
      }

      var shifted = mask >> startBit;

      if (shifted == 0)
      {
         bit = 0;
         return false;
      }

      var offset = BitOperations.TrailingZeroCount(shifted);
      bit = startBit + offset;
      return bit <= maxBit;
   }

   private static int SplitWhitespace(ReadOnlySpan<char> input, Span<Range> ranges)
   {
      var count = 0;
      var i = 0;

      while (i < input.Length)
      {
         while (i < input.Length && char.IsWhiteSpace(input[i]))
         {
            i++;
         }

         if (i >= input.Length)
         {
            break;
         }

         var start = i;

         while (i < input.Length && !char.IsWhiteSpace(input[i]))
         {
            i++;
         }

         if (count >= ranges.Length)
         {
            return count + 1;
         }

         ranges[count++] = new Range(start, i);
      }

      return count;
   }

   private static bool TryParseNumericField(ReadOnlySpan<char> field, int min, int max, out ulong mask)
   {
      mask = 0;

      if (field.IsEmpty)
      {
         return false;
      }

      var pos = 0;

      while (pos <= field.Length)
      {
         var comma = field[pos..].IndexOf(',');
         var part = comma < 0 ? field[pos..] : field[pos..(pos + comma)];

         if (!TryParsePart(part, min, max, isDow: false, isMonth: false, ref mask))
         {
            return false;
         }

         if (comma < 0)
         {
            break;
         }

         pos += comma + 1;
      }

      return mask != 0;
   }

   private static bool TryParseDayOfMonthField(ReadOnlySpan<char> field, out uint mask, out bool lastDayOfMonth)
   {
      mask = 0;
      lastDayOfMonth = false;

      if (field.IsEmpty)
      {
         return false;
      }

      if (field.Length == 1 && field[0] == '?')
      {
         mask = AllDaysOfMonthMask;
         return true;
      }

      ulong fullMask = 0;
      var pos = 0;

      while (pos <= field.Length)
      {
         var comma = field[pos..].IndexOf(',');
         var part = comma < 0 ? field[pos..] : field[pos..(pos + comma)];

         if (part.Equals("L".AsSpan(), StringComparison.OrdinalIgnoreCase))
         {
            lastDayOfMonth = true;
         }
         else if (!TryParsePart(part, 1, 31, isDow: false, isMonth: false, ref fullMask))
         {
            return false;
         }

         if (comma < 0)
         {
            break;
         }

         pos += comma + 1;
      }

      mask = (uint)fullMask;
      return mask != 0 || lastDayOfMonth;
   }

   private static bool TryParseMonthField(ReadOnlySpan<char> field, out ushort mask)
   {
      mask = 0;

      if (field.IsEmpty)
      {
         return false;
      }

      ulong fullMask = 0;
      var pos = 0;

      while (pos <= field.Length)
      {
         var comma = field[pos..].IndexOf(',');
         var part = comma < 0 ? field[pos..] : field[pos..(pos + comma)];

         if (!TryParsePart(part, 1, 12, isDow: false, isMonth: true, ref fullMask))
         {
            return false;
         }

         if (comma < 0)
         {
            break;
         }

         pos += comma + 1;
      }

      mask = (ushort)fullMask;
      return mask != 0;
   }

   private static bool TryParseDayOfWeekField(ReadOnlySpan<char> field, out byte mask)
   {
      mask = 0;

      if (field.IsEmpty)
      {
         return false;
      }

      if (field.Length == 1 && (field[0] == '?' || field[0] == '*'))
      {
         mask = AllDaysOfWeekMask;
         return true;
      }

      ulong rawMask = 0;
      var pos = 0;

      while (pos <= field.Length)
      {
         var comma = field[pos..].IndexOf(',');
         var part = comma < 0 ? field[pos..] : field[pos..(pos + comma)];

         if (!TryParsePart(part, 0, 7, isDow: true, isMonth: false, ref rawMask))
         {
            return false;
         }

         if (comma < 0)
         {
            break;
         }

         pos += comma + 1;
      }

      byte isoMask = 0;

      for (var d = 1; d <= 6; d++)
      {
         if ((rawMask & (1UL << d)) != 0)
         {
            isoMask |= (byte)(1 << (d - 1));
         }
      }

      if ((rawMask & 1UL) != 0 || (rawMask & (1UL << 7)) != 0)
      {
         isoMask |= (byte)(1 << 6);
      }

      mask = isoMask;
      return mask != 0;
   }

   private static bool TryParsePart(ReadOnlySpan<char> part, int min, int max, bool isDow, bool isMonth, ref ulong mask)
   {
      if (part.IsEmpty)
      {
         return false;
      }

      var slashIdx = part.IndexOf('/');
      var step = 1;
      var rangePart = part;

      if (slashIdx >= 0)
      {
         rangePart = part[..slashIdx];
         var stepSpan = part[(slashIdx + 1)..];

         if (stepSpan.IsEmpty
             || !int.TryParse(stepSpan, NumberStyles.None, CultureInfo.InvariantCulture, out step)
             || step <= 0)
         {
            return false;
         }
      }

      int start;
      int end;

      if (rangePart.Length == 1 && rangePart[0] == '*')
      {
         start = isDow ? 1 : min;
         end = max;
      }
      else
      {
         var dashIdx = rangePart.IndexOf('-');

         if (dashIdx >= 0)
         {
            if (!TryParseAtom(rangePart[..dashIdx], min, max, isDow, isMonth, out start)
                || !TryParseAtom(rangePart[(dashIdx + 1)..], min, max, isDow, isMonth, out end))
            {
               return false;
            }

            if (isDow && end == 0 && start >= 1)
            {
               end = 7;
            }

            if (start > end)
            {
               return false;
            }
         }
         else
         {
            if (!TryParseAtom(rangePart, min, max, isDow, isMonth, out start))
            {
               return false;
            }

            end = slashIdx >= 0 ? max : start;
         }
      }

      for (long value = start; value <= end; value += step)
      {
         mask |= 1UL << (int)value;
      }

      return true;
   }

   private static bool TryParseAtom(ReadOnlySpan<char> atom, int min, int max, bool isDow, bool isMonth, out int value)
   {
      value = 0;

      if (atom.IsEmpty)
      {
         return false;
      }

      if (isMonth && atom.Length == 3)
      {
         if (atom.Equals("JAN".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 1; return true; }
         if (atom.Equals("FEB".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 2; return true; }
         if (atom.Equals("MAR".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 3; return true; }
         if (atom.Equals("APR".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 4; return true; }
         if (atom.Equals("MAY".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 5; return true; }
         if (atom.Equals("JUN".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 6; return true; }
         if (atom.Equals("JUL".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 7; return true; }
         if (atom.Equals("AUG".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 8; return true; }
         if (atom.Equals("SEP".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 9; return true; }
         if (atom.Equals("OCT".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 10; return true; }
         if (atom.Equals("NOV".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 11; return true; }
         if (atom.Equals("DEC".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 12; return true; }
      }

      if (isDow && atom.Length == 3)
      {
         if (atom.Equals("SUN".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 0; return true; }
         if (atom.Equals("MON".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 1; return true; }
         if (atom.Equals("TUE".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 2; return true; }
         if (atom.Equals("WED".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 3; return true; }
         if (atom.Equals("THU".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 4; return true; }
         if (atom.Equals("FRI".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 5; return true; }
         if (atom.Equals("SAT".AsSpan(), StringComparison.OrdinalIgnoreCase)) { value = 6; return true; }
      }

      if (!int.TryParse(atom, NumberStyles.None, CultureInfo.InvariantCulture, out value))
      {
         return false;
      }

      return value >= min && value <= max;
   }
}
