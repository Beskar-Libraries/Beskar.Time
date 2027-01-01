using Beskar.Time.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Beskar.Time.Example;

/// <summary>
/// Sample SQLite <see cref="DbContext"/> configured with <c>UseBeskarTime</c> conventions.
/// </summary>
public sealed class ExampleScheduleDbContext : DbContext
{
   /// <summary>Gets the deployments entity set.</summary>
   public DbSet<ScheduledDeploymentEntity> Deployments => Set<ScheduledDeploymentEntity>();

   /// <summary>Initializes a new <see cref="ExampleScheduleDbContext"/>.</summary>
   public ExampleScheduleDbContext(DbContextOptions<ExampleScheduleDbContext> options)
      : base(options)
   {
   }

   /// <inheritdoc />
   protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
   {
      configurationBuilder.UseBeskarTime(storeInstantsAsIsoString: true);
   }

   /// <inheritdoc />
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
      modelBuilder.Entity<ScheduledDeploymentEntity>(entity =>
      {
         entity.ToTable("scheduled_deployments");

         entity.HasKey(x => x.Id);

         entity.Property(x => x.ReleaseCode)
            .HasMaxLength(64)
            .IsRequired();
      });
   }
}
