using DddTemplate.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DddTemplate.IntegrationTests.Infrastructure.Data;

/// <summary>
/// A test-only context built on the production <see cref="DomainDbContext"/>, so tests exercise its real
/// conventions and <c>SaveChanges</c> overrides with a model that has aggregates. <see cref="DataFixture"/> creates
/// its tables next to <see cref="AppDbContext"/>'s.
/// </summary>
internal sealed class ProbeDbContext(DbContextOptions<ProbeDbContext> options) : DomainDbContext(options)
{
    internal DbSet<ProbeAggregate> ProbeAggregates => Set<ProbeAggregate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProbeAggregate>(aggregate =>
        {
            aggregate.Property(probe => probe.Code).HasMaxLength(64);
            aggregate.HasIndex(probe => probe.Code).IsUnique();
            aggregate.Property(probe => probe.Name).HasMaxLength(64);
            aggregate.OwnsOne(probe => probe.Note, note => note.Property(value => value.Text).HasMaxLength(64));
            aggregate.OwnsMany(probe => probe.Lines, line =>
            {
                line.ToTable("ProbeLines");
                line.WithOwner().HasForeignKey("ProbeAggregateId");
                line.HasKey(value => value.Id);
                line.Property(value => value.Description).HasMaxLength(64);
            });
            aggregate.Navigation(probe => probe.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
