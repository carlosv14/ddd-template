using DddTemplate.Domain;
using Microsoft.EntityFrameworkCore;

namespace DddTemplate.EntityFrameworkCore;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DomainDbContext(options), IUnitOfWork
{
    public void Reset() => ChangeTracker.Clear();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
