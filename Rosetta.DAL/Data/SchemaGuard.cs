using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Rosetta.DAL.Data.Contexts;

namespace Rosetta.DAL.Data
{
    // Repairs columns that exist on the entity model but in no EF migration.
    // Program.cs initializes the database with EnsureCreated(), which only creates a database that is
    // not there yet and never alters one that is. A RoshettaDB created before a property was added
    // therefore keeps the old table, and every query that selects the new column fails with
    // "Invalid column name". The ALTER TABLE statements below bring such a database up to date on startup.
    // This is a repair for databases that already exist. A new property still needs its own migration.
    public static class SchemaGuard
    {
        // Table, column and SQL type of everything the model has but the migrations do not create.
        // The table is CUSTOMER_ORDER because CustomerOrderConfiguration maps it that way.
        private static readonly (string Table, string Column, string Type)[] MissingColumns =
        {
            ("CUSTOMER_ORDER", "DeliveryName", "nvarchar(max) NULL"),
            ("CUSTOMER_ORDER", "DeliveryPhone", "nvarchar(max) NULL"),
        };

        public static async Task EnsureColumnsAsync(RoshettaDbContext db, ILogger logger)
        {
            // Only SQL Server has a schema to patch. The in-memory database is built from the model and
            // always has every property, so the guard does nothing there.
            if (db.Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) != true)
                return;

            foreach (var column in MissingColumns)
            {
                // COL_LENGTH is NULL while the column is missing, so a second run adds nothing.
                // The names are left unqualified, like the SQL a migration would generate, so they resolve
                // to the default schema of whoever created the database.
                var sql = $@"
IF OBJECT_ID(N'[{column.Table}]', N'U') IS NOT NULL
   AND COL_LENGTH(N'[{column.Table}]', N'{column.Column}') IS NULL
BEGIN
    ALTER TABLE [{column.Table}] ADD [{column.Column}] {column.Type};
END";

                try
                {
                    await db.Database.ExecuteSqlRawAsync(sql);
                }
                catch (Exception ex)
                {
                    // Only the pages that read this column are broken without it, so log the failure with
                    // the statement that has to be run by hand and let the app start anyway.
                    logger.LogError(ex,
                        "Schema guard could not add {Table}.{Column}. Run this by hand:{NewLine}{Sql}",
                        column.Table, column.Column, Environment.NewLine, sql);
                }
            }
        }
    }
}
