using System.IO;
using Microsoft.Data.Sqlite;

namespace BookCollection.Repositories;

public static class DatabaseInitializer
{
    public static string EnsureDatabase(string dbPath)
    {
        if (File.Exists(dbPath))
            return Path.GetFullPath(dbPath);

        var scriptPath = Path.Combine(AppContext.BaseDirectory, "Database", "init.sql");

        using var connection = new SqliteConnection($"Data Source={dbPath}");
        connection.Open();

        using (var command = connection.CreateCommand())
        {
            command.CommandText = File.ReadAllText(scriptPath);
            command.ExecuteNonQuery();
        }

        return Path.GetFullPath(dbPath);
    }
}