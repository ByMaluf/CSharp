using BarberBillingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BarberBillingApi.Data;

public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options) : DbContext(options)
{
    public DbSet<Billing> Billings => Set<Billing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Billing>();
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.BarberName).IsRequired().HasMaxLength(80);
        entity.Property(x => x.ClientName).IsRequired().HasMaxLength(120);
        entity.Property(x => x.ServiceName).IsRequired().HasMaxLength(120);
        entity.Property(x => x.Notes).HasMaxLength(500);
        entity.Property(x => x.Amount).HasPrecision(18, 2);
        entity.HasIndex(x => x.Date);
    }
}
