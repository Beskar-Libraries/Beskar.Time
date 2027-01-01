using Beskar.Time.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Beskar.Time.Tests.Support;

public sealed class TestTimeDbContext : DbContext
{
   public DbSet<TestTimeEntity> Entries => Set<TestTimeEntity>();

   public TestTimeDbContext(DbContextOptions<TestTimeDbContext> options)
      : base(options)
   {
   }

   protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
   {
      configurationBuilder.UseBeskarTime(storeInstantsAsIsoString: true);
   }

   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
      modelBuilder.Entity<TestTimeEntity>(entity =>
      {
         entity.ToTable("time_entries");
         entity.HasKey(x => x.Id);
         entity.Property(x => x.Label).HasMaxLength(64).IsRequired();
      });
   }
}
