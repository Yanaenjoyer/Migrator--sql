using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace migrator
{
    internal class GetDataBaseType
    {
        public static string GetType(string connectionString)
        {
            var connect = connectionString.ToLower();

            if (connect.Contains("server"))
                return "SQL Server";
            throw new NotSupportedException($"Не удалось определить тип БД по строке: {connectionString}");
        }

        public static DbConnection CreateConnection(string dbType, string connectionString)
        {
            return dbType.ToLowerInvariant() switch
            {
                "sql server" => new SqlConnection(connectionString),
                //"postgresql" => new NpgsqlConnection(connectionString),
                //"mysql" => new MySqlConnection(connectionString),
                //"sqlite" => new SqliteConnection(connectionString),
                _ => throw new NotSupportedException($"Тип БД '{dbType}' не поддерживается. Доступные: sql server, postgresql, mysql, sqlite.")
            };
        }
    }
}
