using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace migrator
{
    public static class Migratormetod
    {
        
        public static async Task Migrate(string connectionString, string dbType)
        {
            Console.WriteLine($"Тип бд {dbType}");



            string folderPath = "Migrations";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), folderPath);

            if (!Directory.Exists(fullPath))
            {
                Console.WriteLine("такой папки нет");
                return;
            }
            string[] sqlfile = Directory.GetFiles(fullPath, "*.sql");
            if (sqlfile.Length == 0)
            {
                Console.WriteLine("там нет sql файлов для выполнения");
                return;
            }
            using var connection = GetDataBaseType.CreateConnection(dbType, connectionString);
            try
            {
                await connection.OpenAsync();
                Console.WriteLine("подключено");
            }
            catch (Exception ex)
            {

                Console.WriteLine($"Ошибка подключения: {ex.Message}");
                return;
            }

            await MigrationsHash.MigrationsHistoryHashTable(connection, dbType);

            foreach (string file in sqlfile.OrderBy(f => f)) 
            {
                string fileName = Path.GetFileName(file);
                string sql = await File.ReadAllTextAsync(file);
                string hash = ComputeSHA256(sql);

                if (await IsMigrationApplied(connection, fileName, hash))
                {
                    Console.WriteLine($"Миграция '{fileName}' уже применена.");
                    continue;
                }

                Console.WriteLine($"Выполняется миграция: {fileName}");

                using var transaction = connection.BeginTransaction();
                try
                {
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = sql;
                    await command.ExecuteNonQueryAsync();

                    await RecordMigration((SqlConnection)connection, fileName, hash, transaction);

                    transaction.Commit();
                    Console.WriteLine($"Миграция '{fileName}' успешно применена.");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    Console.WriteLine($"Ошибка при выполнении '{fileName}': {ex.Message}");
                    throw;
                }
            }

        }
        private static string ComputeSHA256(string input)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            byte[] hashBytes = sha256.ComputeHash(bytes);
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
        }
        private static async Task RecordMigration(SqlConnection connection, string migrationId, string hash, DbTransaction transaction)
        {
            string sql = @"
            INSERT INTO __MigrationsHistory (MigrationId, Hash)
            VALUES (@MigrationId, @Hash)";

            using var cmd = connection.CreateCommand();
            cmd.Transaction = (SqlTransaction)transaction;
            cmd.CommandText = sql;

            var paramId = cmd.CreateParameter();
            paramId.ParameterName = "@MigrationId";
            paramId.Value = migrationId;
            cmd.Parameters.Add(paramId);

            var paramHash = cmd.CreateParameter();
            paramHash.ParameterName = "@Hash";
            paramHash.Value = hash;
            cmd.Parameters.Add(paramHash);

            var paramDate = cmd.CreateParameter();
            paramDate.ParameterName = "@AppliedAt";
            paramDate.Value = DateTime.UtcNow;
            cmd.Parameters.Add(paramDate);

            await cmd.ExecuteNonQueryAsync();
        }

        private static async Task<bool> IsMigrationApplied(DbConnection connection, string MigrationName, string hash)
        {
            string sql = @"
            SELECT Hash FROM __MigrationsHistory 
            WHERE MigrationId = @MigrationId";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;

            var param = cmd.CreateParameter();
            param.ParameterName = "@MigrationId";
            param.Value = MigrationName;
            cmd.Parameters.Add(param);

            var result = await cmd.ExecuteScalarAsync();
            if (result == null) return false;

            string storedHash = result.ToString();
            if (storedHash != hash)
            {
                throw new InvalidOperationException(
                    $"Миграция '{MigrationName}' уже применялась, но её содержимое изменилось.\n" +
                    $"Было: {storedHash}\nСтало: {hash}\nСоздайте новый файл миграции.");
            }

            return true;

        }
       
    }
    
}
