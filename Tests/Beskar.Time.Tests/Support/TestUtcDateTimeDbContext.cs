using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.Contracts.Models;
using Beskar.Time.EntityFrameworkCore.Converters;
using Microsoft.EntityFrameworkCore;

namespace Beskar.Time.Tests.Support;

public sealed class TestUtcDateTimeDbContext : DbContext
{
   private readonly ITimeZoneProvider _provider;

   public DbSet<TestUtcDateTimeEntity> Records => Set<TestUtcDateTimeEntity>();

   public TestUtcDateTimeDbContext(DbContextOptions<TestUtcDateTimeDbContext> options, ITimeZoneProvider provider)
      : base(options)
   {
      _provider = provider;
   }

   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
      modelBuilder.Entity<TestUtcDateTimeEntity>(entity =>
      {
         entity.ToTable("utc_datetime_records");
         entity.HasKey(x => x.Id);

         entity.Property(x => x.RecordedAtUtc)
            .HasConversion(new InstantDateTimeUtcValueConverter());

         entity.Property(x => x.CustomZonedAt)
            .HasConversion(new ZonedDateTimeStringValueConverter(_provider))
            .IsUnicode(false)
            .HasMaxLength(200);
      });
   }
}
