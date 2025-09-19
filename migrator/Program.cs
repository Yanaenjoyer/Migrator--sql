using Microsoft.Data.SqlClient;
using System;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace migrator
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            


            string connectionString = "Server=(localdb)\\MSSQLLocalDB; Database=mig; Trusted_Connection=true;TrustServerCertificate=true;";
            string dbType = GetDataBaseType.GetType(connectionString);
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            await MigrationsHash.MigrationsHistoryHashTable(connection, dbType);

            await Migratormetod.Migrate(connectionString, dbType);
        }
    }
}
