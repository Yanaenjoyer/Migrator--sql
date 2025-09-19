using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace migrator
{
    internal class MigrationsHash
    {
        public static async Task MigrationsHistoryHashTable(DbConnection connection, string dbType)
        {
            string createTableBd = dbType.ToLowerInvariant() switch
            {
                "sql server" => @"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '__MigrationsHistory')
            CREATE TABLE __MigrationsHistory (
                MigrationId NVARCHAR(255) NOT NULL PRIMARY KEY,
                Hash CHAR(64) NOT NULL,
                AppliedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            )",
                "postgresql" => @"
            CREATE TABLE IF NOT EXISTS ""__MigrationsHistory"" (
                ""MigrationId"" VARCHAR(255) NOT NULL PRIMARY KEY,
                ""Hash"" CHAR(64) NOT NULL,
                ""AppliedAt"" TIMESTAMP NOT NULL DEFAULT NOW()
            )",
                "mysql" => @"
            CREATE TABLE IF NOT EXISTS `__MigrationsHistory` (
                `MigrationId` VARCHAR(255) NOT NULL PRIMARY KEY,
                `Hash` CHAR(64) NOT NULL,
                `AppliedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
                "sqlite" => @"
            CREATE TABLE IF NOT EXISTS __MigrationsHistory (
                MigrationId TEXT NOT NULL PRIMARY KEY,
                Hash TEXT NOT NULL,
                AppliedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
                _ => throw new NotSupportedException($"Неподдерживаемый тип БД: {dbType}")
            };

            using var cmd = connection.CreateCommand();
            cmd.CommandText = createTableBd;
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
