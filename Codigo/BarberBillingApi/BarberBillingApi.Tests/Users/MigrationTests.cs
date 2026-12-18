using BarberBillingApi.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BarberBillingApi.Tests.Users;

public sealed class MigrationTests
{
    [Fact]
    public async Task ExistingBillingSurvivesUpgradeWithoutBeingClaimedByAnyAccount()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        // Formato legado do EnsureCreated, sem __EFMigrationsHistory nem OwnerId.
        await using var setup = connection.CreateCommand();
        setup.CommandText = """
            CREATE TABLE Billings (
                Id TEXT PRIMARY KEY NOT NULL, Date TEXT NOT NULL, BarberName TEXT NOT NULL,
                ClientName TEXT NOT NULL, ServiceName TEXT NOT NULL, Amount TEXT NOT NULL,
                PaymentMethod INTEGER NOT NULL, Status INTEGER NOT NULL, Notes TEXT NULL,
                CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL
            );
            CREATE INDEX IX_Billings_Date ON Billings(Date);
            INSERT INTO Billings VALUES ($id, '2024-03-04', 'Ana', 'Bia', 'Corte', '250.00',
                0, 0, NULL, '2024-03-04 12:00:00', '2024-03-04 12:00:00');
            """;
        var id = Guid.NewGuid();
        setup.Parameters.AddWithValue("$id", id);
        await setup.ExecuteNonQueryAsync();

        var options = new DbContextOptionsBuilder<BillingDbContext>().UseSqlite(connection).Options;
        await using var db = new BillingDbContext(options);
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Empty(await db.Users.ToListAsync());
        var billing = await db.Billings.SingleAsync();
        Assert.Equal(id, billing.Id);
        Assert.Equal(250m, billing.Amount);
        Assert.Equal("Corte", billing.ServiceName);
        Assert.Null(billing.OwnerId);
    }
}
