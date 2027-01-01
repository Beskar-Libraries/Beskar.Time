using Beskar.Time.EntityFrameworkCore.Extensions;
using Beskar.Time.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Beskar.Time.Tests.Support;

public sealed class TestTicksTimeDbContext : DbContext
{
   public DbSet<TestTimeEntity> Entries => Set<TestTimeEntity>();

   public TestTicksTimeDbContext(DbContextOptions<TestTicksTimeDbContext> options)
      : base(options)
   {
   }

   protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
   {
      configurationBuilder.UseBeskarTime(storeInstantsAsIsoString: false);
   }

   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
      modelBuilder.Entity<TestTimeEntity>(entity =>
      {
         entity.ToTable("time_entries_ticks");
         entity.HasKey(x => x.Id);
         entity.Property(x => x.Label).HasMaxLength(64).IsRequired();
      });
   }
}
