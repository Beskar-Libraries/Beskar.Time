using System.Globalization;
using Beskar.Time.Clocks;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.Scheduling;
using Beskar.Time.TimeZones;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Time.Validation;

/// <summary>
/// Allocation-free <see cref="ValidationContext"/> extensions validating <c>Beskar.Time</c> instants, dates, durations, intervals, time zones, business hours, and Cron expressions.
/// </summary>
public static class TimeValidationContextExtensions
{
   extension(ref ValidationContext context)
   {
      /// <summary>Validates that <paramref name="value"/> falls within <paramref name="minInclusive"/> and <paramref name="maxInclusive"/>.</summary>
      public bool ValidateInstantRange(
         string propertyName,
         Instant value,
         Instant minInclusive,
         Instant maxInclusive)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minInclusive > maxInclusive)
         {
            throw new ArgumentException("minInclusive must not be greater than maxInclusive.", nameof(maxInclusive));
         }

         if (value >= minInclusive && value <= maxInclusive)
         {
            return true;
         }

         var minText = minInclusive.ToString("G", CultureInfo.InvariantCulture);
         var maxText = maxInclusive.ToString("G", CultureInfo.InvariantCulture);

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.OutOfRange,
            $"'{propertyName}' must be between {minText} and {maxText}.",
            attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
            min: minText,
            max: maxText);

         return false;
      }

      /// <summary>Validates that <paramref name="value"/> is not in the future relative to <paramref name="clock"/> plus optional <paramref name="allowedSkew"/>.</summary>
      public bool ValidateNotInFuture(
         string propertyName,
         Instant value,
         IClock? clock = null,
         Duration allowedSkew = default)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (allowedSkew.IsNegative)
         {
            throw new ArgumentOutOfRangeException(nameof(allowedSkew), allowedSkew, "Allowed skew must be non-negative.");
         }

         var now = (clock ?? SystemClock.Instance).GetCurrentInstant();
         var limit = now;

         if (allowedSkew.IsPositive)
         {
            var plus = now.TryPlus(allowedSkew);
            limit = plus.HasValue ? plus.Success : Instant.MaxValue;
         }

         if (value <= limit)
         {
            return true;
         }

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.MustNotBeInFuture,
            $"'{propertyName}' must not be in the future.",
            attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
            max: limit.ToString("G", CultureInfo.InvariantCulture));

         return false;
      }

      /// <summary>Validates that <paramref name="value"/> is not in the past relative to <paramref name="clock"/> minus optional <paramref name="allowedSkew"/>.</summary>
      public bool ValidateNotInPast(
         string propertyName,
         Instant value,
         IClock? clock = null,
         Duration allowedSkew = default)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (allowedSkew.IsNegative)
         {
            throw new ArgumentOutOfRangeException(nameof(allowedSkew), allowedSkew, "Allowed skew must be non-negative.");
         }

         var now = (clock ?? SystemClock.Instance).GetCurrentInstant();
         var limit = now;

         if (allowedSkew.IsPositive)
         {
            var minus = now.TryMinus(allowedSkew);
            limit = minus.HasValue ? minus.Success : Instant.MinValue;
         }

         if (value >= limit)
         {
            return true;
         }

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.MustNotBeInPast,
            $"'{propertyName}' must not be in the past.",
            attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
            min: limit.ToString("G", CultureInfo.InvariantCulture));

         return false;
      }

      /// <summary>Validates that <paramref name="value"/> lies within <paramref name="minInclusive"/> and <paramref name="maxInclusive"/>.</summary>
      public bool ValidateLocalDateRange(
         string propertyName,
         LocalDate value,
         LocalDate minInclusive,
         LocalDate maxInclusive)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minInclusive > maxInclusive)
         {
            throw new ArgumentException("minInclusive must not be greater than maxInclusive.", nameof(maxInclusive));
         }

         if (value >= minInclusive && value <= maxInclusive)
         {
            return true;
         }

         var minText = minInclusive.ToString("G", CultureInfo.InvariantCulture);
         var maxText = maxInclusive.ToString("G", CultureInfo.InvariantCulture);

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.OutOfRange,
            $"'{propertyName}' must be between {minText} and {maxText}.",
            attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
            min: minText,
            max: maxText);

         return false;
      }

      /// <summary>Validates that <paramref name="birthDate"/> meets <paramref name="minimumYears"/> completed years at <paramref name="referenceDate"/>.</summary>
      public bool ValidateMinimumAge(
         string propertyName,
         LocalDate birthDate,
         int minimumYears,
         LocalDate referenceDate)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minimumYears < 0)
         {
            throw new ArgumentOutOfRangeException(nameof(minimumYears), minimumYears, "Minimum age years must be non-negative.");
         }

         var age = birthDate.AgeAt(referenceDate);

         if (age >= minimumYears)
         {
            return true;
         }

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.MinimumAgeNotMet,
            $"'{propertyName}' must represent an age of at least {minimumYears.ToString(CultureInfo.InvariantCulture)} years.",
            attemptedValue: birthDate.ToString("G", CultureInfo.InvariantCulture),
            min: minimumYears.ToString(CultureInfo.InvariantCulture));

         return false;
      }

      /// <summary>Validates that <paramref name="date"/> is a working business day in <paramref name="calendar"/>.</summary>
      public bool ValidateBusinessDay(
         string propertyName,
         LocalDate date,
         IBusinessCalendar calendar)
      {
         ArgumentNullException.ThrowIfNull(propertyName);
         ArgumentNullException.ThrowIfNull(calendar);

         if (calendar.IsBusinessDay(date))
         {
            return true;
         }

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.NotABusinessDay,
            $"'{propertyName}' ({date.ToString("G", CultureInfo.InvariantCulture)}) is not a business day in calendar '{calendar.Name}'.",
            attemptedValue: date.ToString("G", CultureInfo.InvariantCulture),
            target: calendar.Name);

         return false;
      }

      /// <summary>Validates that <paramref name="value"/> falls on a business day within operating hours of <paramref name="calendar"/>.</summary>
      public bool ValidateWithinBusinessHours(
         string propertyName,
         ZonedDateTime value,
         IBusinessCalendar calendar)
      {
         ArgumentNullException.ThrowIfNull(propertyName);
         ArgumentNullException.ThrowIfNull(calendar);

         if (calendar.IsWithinBusinessHours(value))
         {
            return true;
         }

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.OutsideBusinessHours,
            $"'{propertyName}' ({value.ToString("G", CultureInfo.InvariantCulture)}) falls outside business hours for calendar '{calendar.Name}'.",
            attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
            target: calendar.Name);

         return false;
      }

      /// <summary>Validates a <see cref="Duration"/> against sign and optional min/max bounds.</summary>
      public bool ValidateDuration(
         string propertyName,
         Duration value,
         bool requirePositive = false,
         bool requireNonNegative = false,
         Duration? minInclusive = null,
         Duration? maxInclusive = null)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minInclusive.HasValue && maxInclusive.HasValue && minInclusive.Value > maxInclusive.Value)
         {
            throw new ArgumentException("minInclusive must not be greater than maxInclusive.", nameof(maxInclusive));
         }

         var valid = true;

         if (requirePositive && !value.IsPositive)
         {
            context.AddError(
               propertyName,
               TimeValidationErrorCodes.DurationMustBePositive,
               $"'{propertyName}' must be strictly greater than zero.",
               attemptedValue: value.ToString("G", CultureInfo.InvariantCulture));

            valid = false;
         }
         else if (requireNonNegative && value.IsNegative)
         {
            context.AddError(
               propertyName,
               TimeValidationErrorCodes.DurationMustBeNonNegative,
               $"'{propertyName}' must not be negative.",
               attemptedValue: value.ToString("G", CultureInfo.InvariantCulture));

            valid = false;
         }

         if (minInclusive.HasValue && value < minInclusive.Value)
         {
            var minText = minInclusive.Value.ToString("G", CultureInfo.InvariantCulture);

            context.AddError(
               propertyName,
               TimeValidationErrorCodes.OutOfRange,
               $"'{propertyName}' must be at least {minText}.",
               attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
               min: minText);

            valid = false;
         }

         if (maxInclusive.HasValue && value > maxInclusive.Value)
         {
            var maxText = maxInclusive.Value.ToString("G", CultureInfo.InvariantCulture);

            context.AddError(
               propertyName,
               TimeValidationErrorCodes.OutOfRange,
               $"'{propertyName}' must not exceed {maxText}.",
               attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
               max: maxText);

            valid = false;
         }

         return valid;
      }

      /// <summary>Validates a timeline <see cref="Interval"/> for boundedness and optional duration bounds.</summary>
      public bool ValidateInterval(
         string propertyName,
         Interval value,
         bool requireBounded = false,
         Duration? minDuration = null,
         Duration? maxDuration = null)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minDuration.HasValue && maxDuration.HasValue && minDuration.Value > maxDuration.Value)
         {
            throw new ArgumentException("minDuration must not be greater than maxDuration.", nameof(maxDuration));
         }

         if (!value.IsBounded)
         {
            if (requireBounded || minDuration.HasValue || maxDuration.HasValue)
            {
               context.AddError(
                  propertyName,
                  TimeValidationErrorCodes.IntervalMustBeBounded,
                  $"'{propertyName}' must have both a finite start and finite end.",
                  attemptedValue: value.ToString("G", CultureInfo.InvariantCulture));

               return false;
            }

            return true;
         }

         var length = value.Duration;
         var valid = true;

         if (minDuration.HasValue && length < minDuration.Value)
         {
            var minText = minDuration.Value.ToString("G", CultureInfo.InvariantCulture);

            context.AddError(
               propertyName,
               TimeValidationErrorCodes.IntervalLengthOutOfRange,
               $"'{propertyName}' duration must be at least {minText}.",
               attemptedValue: length.ToString("G", CultureInfo.InvariantCulture),
               min: minText);

            valid = false;
         }

         if (maxDuration.HasValue && length > maxDuration.Value)
         {
            var maxText = maxDuration.Value.ToString("G", CultureInfo.InvariantCulture);

            context.AddError(
               propertyName,
               TimeValidationErrorCodes.IntervalLengthOutOfRange,
               $"'{propertyName}' duration must not exceed {maxText}.",
               attemptedValue: length.ToString("G", CultureInfo.InvariantCulture),
               max: maxText);

            valid = false;
         }

         return valid;
      }

      /// <summary>Validates an inclusive <see cref="DateInterval"/> against optional minimum and maximum day lengths.</summary>
      public bool ValidateDateInterval(
         string propertyName,
         DateInterval value,
         int? minDays = null,
         int? maxDays = null)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minDays.HasValue && maxDays.HasValue && minDays.Value > maxDays.Value)
         {
            throw new ArgumentException("minDays must not be greater than maxDays.", nameof(maxDays));
         }

         var valid = true;

         if (minDays.HasValue && value.Length < minDays.Value)
         {
            context.AddError(
               propertyName,
               TimeValidationErrorCodes.IntervalLengthOutOfRange,
               $"'{propertyName}' must span at least {minDays.Value.ToString(CultureInfo.InvariantCulture)} day(s).",
               attemptedValue: value.Length.ToString(CultureInfo.InvariantCulture),
               min: minDays.Value.ToString(CultureInfo.InvariantCulture));

            valid = false;
         }

         if (maxDays.HasValue && value.Length > maxDays.Value)
         {
            context.AddError(
               propertyName,
               TimeValidationErrorCodes.IntervalLengthOutOfRange,
               $"'{propertyName}' must span at most {maxDays.Value.ToString(CultureInfo.InvariantCulture)} day(s).",
               attemptedValue: value.Length.ToString(CultureInfo.InvariantCulture),
               max: maxDays.Value.ToString(CultureInfo.InvariantCulture));

            valid = false;
         }

         return valid;
      }

      /// <summary>Validates that <paramref name="candidateTimeZoneId"/> resolves to a real time zone in <paramref name="provider"/>.</summary>
      public bool ValidateTimeZoneId(
         string propertyName,
         ReadOnlySpan<char> candidateTimeZoneId,
         ITimeZoneProvider? provider = null)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         var activeProvider = provider ?? DateTimeZoneProviders.Default;

         if (activeProvider.Contains(candidateTimeZoneId))
         {
            return true;
         }

         var attempted = candidateTimeZoneId.Length <= 64 ? new string(candidateTimeZoneId) : "<oversized>";

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.InvalidTimeZone,
            $"'{propertyName}' must be a recognized IANA or canonical time zone identifier.",
            attemptedValue: attempted);

         return false;
      }

      /// <summary>Validates that <paramref name="timeZoneId"/> resolves to a real time zone in <paramref name="provider"/>.</summary>
      public bool ValidateTimeZoneId(
         string propertyName,
         TimeZoneId timeZoneId,
         ITimeZoneProvider? provider = null)
         => context.ValidateTimeZoneId(propertyName, timeZoneId.Value.AsSpan(), provider);

      /// <summary>Validates a <see cref="ZonedDateTime"/> against optional expected zone ID and instant range bounds.</summary>
      public bool ValidateZonedDateTime(
         string propertyName,
         ZonedDateTime value,
         string? expectedZoneId = null,
         Instant? minInstant = null,
         Instant? maxInstant = null)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minInstant.HasValue && maxInstant.HasValue && minInstant.Value > maxInstant.Value)
         {
            throw new ArgumentException("minInstant must not be greater than maxInstant.", nameof(maxInstant));
         }

         var valid = true;

         if (!string.IsNullOrEmpty(expectedZoneId)
             && !string.Equals(value.Zone.Id, expectedZoneId, StringComparison.Ordinal))
         {
            context.AddError(
               propertyName,
               TimeValidationErrorCodes.ZoneMismatch,
               $"'{propertyName}' must be anchored in time zone '{expectedZoneId}'.",
               attemptedValue: value.Zone.Id,
               target: expectedZoneId);

            valid = false;
         }

         var instant = value.ToInstant();

         if (minInstant.HasValue && instant < minInstant.Value)
         {
            var minText = minInstant.Value.ToString("G", CultureInfo.InvariantCulture);

            context.AddError(
               propertyName,
               TimeValidationErrorCodes.OutOfRange,
               $"'{propertyName}' must not precede {minText}.",
               attemptedValue: instant.ToString("G", CultureInfo.InvariantCulture),
               min: minText);

            valid = false;
         }

         if (maxInstant.HasValue && instant > maxInstant.Value)
         {
            var maxText = maxInstant.Value.ToString("G", CultureInfo.InvariantCulture);

            context.AddError(
               propertyName,
               TimeValidationErrorCodes.OutOfRange,
               $"'{propertyName}' must not follow {maxText}.",
               attemptedValue: instant.ToString("G", CultureInfo.InvariantCulture),
               max: maxText);

            valid = false;
         }

         return valid;
      }

      /// <summary>Validates that <paramref name="expression"/> is a valid 5-field or 6-field Cron expression.</summary>
      public bool ValidateCronExpression(string propertyName, ReadOnlySpan<char> expression)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         var parsed = CronSchedule.TryParse(expression);

         if (parsed.HasValue)
         {
            return true;
         }

         var attempted = expression.Length <= 128 ? new string(expression) : "<oversized>";

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.InvalidCronExpression,
            parsed.Error.Message,
            attemptedValue: attempted);

         return false;
      }

      /// <summary>Validates that <paramref name="value"/> falls within <paramref name="minInclusive"/> and <paramref name="maxInclusive"/>.</summary>
      public bool ValidateLocalDateTimeRange(
         string propertyName,
         LocalDateTime value,
         LocalDateTime minInclusive,
         LocalDateTime maxInclusive)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         if (minInclusive > maxInclusive)
         {
            throw new ArgumentException("minInclusive must not be greater than maxInclusive.", nameof(maxInclusive));
         }

         if (value >= minInclusive && value <= maxInclusive)
         {
            return true;
         }

         var minText = minInclusive.ToString("G", CultureInfo.InvariantCulture);
         var maxText = maxInclusive.ToString("G", CultureInfo.InvariantCulture);

         context.AddError(
            propertyName,
            TimeValidationErrorCodes.OutOfRange,
            $"'{propertyName}' must be between {minText} and {maxText}.",
            attemptedValue: value.ToString("G", CultureInfo.InvariantCulture),
            min: minText,
            max: maxText);

         return false;
      }

      /// <summary>Validates a <see cref="Period"/> against non-zero and date-only constraints.</summary>
      public bool ValidatePeriod(
         string propertyName,
         Period value,
         bool requireNonZero = false,
         bool requireDateOnly = false)
      {
         ArgumentNullException.ThrowIfNull(propertyName);

         var valid = true;

         if (requireNonZero && value.IsZero)
         {
            context.AddError(
               propertyName,
               TimeValidationErrorCodes.InvalidPeriod,
               $"'{propertyName}' must not be a zero period.",
               attemptedValue: value.ToString("G", CultureInfo.InvariantCulture));

            valid = false;
         }

         if (requireDateOnly && value.HasTimeUnits)
         {
            context.AddError(
               propertyName,
               TimeValidationErrorCodes.InvalidPeriod,
               $"'{propertyName}' must contain calendar date units only.",
               attemptedValue: value.ToString("G", CultureInfo.InvariantCulture));

            valid = false;
         }

         return valid;
      }
   }
}
