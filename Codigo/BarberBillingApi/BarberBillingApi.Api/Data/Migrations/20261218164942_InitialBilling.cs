using Microsoft.EntityFrameworkCore.Migrations;

namespace BarberBillingApi.Api.Data.Migrations;

public partial class InitialBilling : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // A primeira versão já criava este esquema via EnsureCreated.
        // O mesmo ponto de partida funciona para um arquivo novo ou legado.
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS "Billings" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_Billings" PRIMARY KEY,
                "Date" TEXT NOT NULL,
                "BarberName" TEXT NOT NULL,
                "ClientName" TEXT NOT NULL,
                "ServiceName" TEXT NOT NULL,
                "Amount" TEXT NOT NULL,
                "PaymentMethod" INTEGER NOT NULL,
                "Status" INTEGER NOT NULL,
                "Notes" TEXT NULL,
                "CreatedAt" TEXT NOT NULL,
                "UpdatedAt" TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_Billings_Date" ON "Billings" ("Date");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // A tabela pode ser anterior ao histórico de migrations. Preservar os dados.
    }
}
