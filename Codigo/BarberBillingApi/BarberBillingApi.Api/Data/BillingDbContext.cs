using BarberBillingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BarberBillingApi.Data;

public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options) : DbContext(options)
{
    public DbSet<Billing> Billings => Set<Billing>();

    public DbSet<User> Users => Set<User>();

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
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        var user = modelBuilder.Entity<User>();
        user.HasKey(x => x.Id);
        user.Property(x => x.Id).ValueGeneratedNever();
        user.Property(x => x.Name).IsRequired().HasMaxLength(100);
        user.Property(x => x.Email).IsRequired().HasMaxLength(254);
        user.Property(x => x.NormalizedEmail).IsRequired().HasMaxLength(254);
        user.HasIndex(x => x.NormalizedEmail).IsUnique();
        user.Property(x => x.PasswordHash).IsRequired();
        // O SQLite armazena a data sem o DateTimeKind.
        user.Property(x => x.CreatedAt).HasConversion(
            value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        user.Property(x => x.UpdatedAt).HasConversion(
            value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}
