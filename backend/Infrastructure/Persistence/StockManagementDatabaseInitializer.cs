using System.Data;
using Microsoft.EntityFrameworkCore;

namespace StockManagement.Infrastructure.Persistence;

public static class StockManagementDatabaseInitializer
{
    private const string CreateFoodBatchesSchemaSql =
        """
        CREATE TABLE IF NOT EXISTS "FoodBatches" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_FoodBatches" PRIMARY KEY,
            "RemainingQuantity" INTEGER NOT NULL,
            "ExpirationDate" TEXT NOT NULL,
            "ArticleEan13" TEXT NOT NULL,
            CONSTRAINT "FK_FoodBatches_Articles_ArticleEan13"
                FOREIGN KEY ("ArticleEan13") REFERENCES "Articles" ("Ean13")
                ON DELETE CASCADE
        );

        CREATE INDEX IF NOT EXISTS "IX_FoodBatches_ArticleEan13"
            ON "FoodBatches" ("ArticleEan13");
        """;

    private const string MigrateLegacyFoodStockSql =
        """
        WITH "LegacyFoodStocks" AS (
            SELECT
                article."Ean13",
                article."ExpirationDate",
                COALESCE((
                    SELECT movement."Id"
                    FROM "StockMovements" AS movement
                    WHERE movement."ArticleEan13" = article."Ean13"
                      AND movement."Type" = 'InventoryAdjustment'
                    ORDER BY movement."Id" DESC
                    LIMIT 1
                ), 0) AS "LastInventoryId"
            FROM "Articles" AS article
            WHERE article."ArticleType" = 'Food'
              AND article."ExpirationDate" IS NOT NULL
        ),
        "CalculatedStocks" AS (
            SELECT
                legacy."Ean13",
                legacy."ExpirationDate",
                COALESCE((
                    SELECT movement."Quantity"
                    FROM "StockMovements" AS movement
                    WHERE movement."Id" = legacy."LastInventoryId"
                ), 0) + COALESCE((
                    SELECT SUM(
                        CASE movement."Type"
                            WHEN 'Provisioning' THEN movement."Quantity"
                            WHEN 'Sale' THEN -movement."Quantity"
                            ELSE 0
                        END)
                    FROM "StockMovements" AS movement
                    WHERE movement."ArticleEan13" = legacy."Ean13"
                      AND movement."Id" > legacy."LastInventoryId"
                ), 0) AS "RemainingQuantity"
            FROM "LegacyFoodStocks" AS legacy
        )
        INSERT INTO "FoodBatches" (
            "Id",
            "RemainingQuantity",
            "ExpirationDate",
            "ArticleEan13")
        SELECT
            lower(hex(randomblob(16))),
            stock."RemainingQuantity",
            stock."ExpirationDate",
            stock."Ean13"
        FROM "CalculatedStocks" AS stock
        WHERE stock."RemainingQuantity" > 0
          AND NOT EXISTS (
              SELECT 1
              FROM "FoodBatches" AS batch
              WHERE batch."ArticleEan13" = stock."Ean13"
          );
        """;

    public static async Task InitializeAsync(
        StockManagementDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            CreateFoodBatchesSchemaSql,
            cancellationToken);

        if (await HasLegacyExpirationDateColumnAsync(dbContext, cancellationToken))
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                MigrateLegacyFoodStockSql,
                cancellationToken);
        }
    }

    private static async Task<bool> HasLegacyExpirationDateColumnAsync(
        StockManagementDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var shouldCloseConnection = connection.State != ConnectionState.Open;

        if (shouldCloseConnection)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info('Articles');";

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (string.Equals(
                    reader.GetString(1),
                    "ExpirationDate",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            if (shouldCloseConnection)
            {
                await connection.CloseAsync();
            }
        }
    }
}
