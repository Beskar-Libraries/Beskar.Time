namespace Beskar.Time.Validation;

/// <summary>
/// Stable machine-readable validation error codes emitted by <c>Beskar.Time.Validation</c>.
/// </summary>
public static class TimeValidationErrorCodes
{
   /// <summary>Temporal value fell outside inclusive lower/upper bounds.</summary>
   public const string OutOfRange = "time.out_of_range";

   /// <summary>Instant must not be in the future relative to the active clock.</summary>
   public const string MustNotBeInFuture = "time.must_not_be_in_future";

   /// <summary>Instant must not be in the past relative to the active clock.</summary>
   public const string MustNotBeInPast = "time.must_not_be_in_past";

   /// <summary>Birth date did not satisfy the minimum required age at the reference date.</summary>
   public const string MinimumAgeNotMet = "time.minimum_age_not_met";

   /// <summary>Calendar date is not a working business day in the target business calendar.</summary>
   public const string NotABusinessDay = "time.not_business_day";

   /// <summary>Zoned date-time falls outside the target business calendar's operating hours.</summary>
   public const string OutsideBusinessHours = "time.outside_business_hours";

   /// <summary>Duration must be strictly positive.</summary>
   public const string DurationMustBePositive = "time.duration_must_be_positive";

   /// <summary>Duration must not be negative.</summary>
   public const string DurationMustBeNonNegative = "time.duration_must_be_non_negative";

   /// <summary>Interval requires bounded start and end instants.</summary>
   public const string IntervalMustBeBounded = "time.interval_must_be_bounded";

   /// <summary>Interval duration or date-interval length violated configured bounds.</summary>
   public const string IntervalLengthOutOfRange = "time.interval_length_out_of_range";

   /// <summary>Time zone identifier was malformed or unrecognized by the active provider.</summary>
   public const string InvalidTimeZone = "time.invalid_time_zone";

   /// <summary>Zoned timestamp did not belong to the expected time zone.</summary>
   public const string ZoneMismatch = "time.zone_mismatch";

   /// <summary>Cron expression failed syntax or range validation.</summary>
   public const string InvalidCronExpression = "time.invalid_cron_expression";

   /// <summary>Calendar period violated non-zero or date-only constraints.</summary>
   public const string InvalidPeriod = "time.invalid_period";
}
