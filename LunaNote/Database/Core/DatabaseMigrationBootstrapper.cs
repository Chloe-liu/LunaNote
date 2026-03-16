using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Data;

namespace LunaNote.Database
{
    public static class DatabaseMigrationBootstrapper
    {
        public static void ApplyMigrations(LunaNoteDbContext dbContext)
        {
            if (NeedsLegacyBaseline(dbContext))
            {
                BaselineLegacySchema(dbContext);
            }

            dbContext.Database.Migrate();
        }

        private static bool NeedsLegacyBaseline(LunaNoteDbContext dbContext)
        {
            var migrationIds = dbContext.Database.GetMigrations().ToList();
            if (migrationIds.Count == 0)
            {
                return false;
            }

            return !TableExists(dbContext, "__EFMigrationsHistory")
                && TableExists(dbContext, "Tasks")
                && TableExists(dbContext, "AppSettings");
        }

        private static void BaselineLegacySchema(LunaNoteDbContext dbContext)
        {
            var initialMigrationId = dbContext.Database.GetMigrations().First();
            var productVersion = dbContext.Model.GetProductVersion() ?? "8.0.12";

            dbContext.Database.ExecuteSqlRaw(
                @"IF OBJECT_ID(N'[__EFMigrationsHistory]', N'U') IS NULL
                  BEGIN
                      CREATE TABLE [__EFMigrationsHistory](
                          [MigrationId] nvarchar(150) NOT NULL,
                          [ProductVersion] nvarchar(32) NOT NULL,
                          CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
                      );
                  END");

            dbContext.Database.ExecuteSqlRaw(
                @"IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = {0})
                  BEGIN
                      INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES ({0}, {1});
                  END",
                initialMigrationId,
                productVersion);
        }

        private static bool TableExists(LunaNoteDbContext dbContext, string tableName)
        {
            var connection = dbContext.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;

            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(1) FROM sys.tables WHERE name = @tableName";

                var parameter = command.CreateParameter();
                parameter.ParameterName = "@tableName";
                parameter.Value = tableName;
                command.Parameters.Add(parameter);

                var result = Convert.ToInt32(command.ExecuteScalar());
                return result > 0;
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }
    }
}
