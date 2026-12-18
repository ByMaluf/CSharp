using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace BarberBillingApi.Tests.Users;

// Arquivo único por execução. Pooling desativado para permitir remoção também no Windows.
public sealed class BarberApiFactory : WebApplicationFactory<Program>
{
    private readonly string database = Path.Combine(Path.GetTempPath(), $"barber-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = database, Pooling = false };
        builder.UseEnvironment("Development")
            .UseSetting("ConnectionStrings:Billing", connection.ToString())
            .UseSetting("Logging:LogLevel:Default", "Warning");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        File.Delete(database);
        File.Delete(database + "-wal");
        File.Delete(database + "-shm");
    }
}
