using Microsoft.Data.Sqlite;

namespace FamilyQuests.API.Data;

public class DatabaseConnection
{
    private readonly string _connectionString;

    public DatabaseConnection(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var connectionString = configuration
            .GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Database connection string is missing.");

        var builder = new SqliteConnectionStringBuilder(connectionString);

        if (!Path.IsPathRooted(builder.DataSource))
        {
            builder.DataSource = Path.Combine(
                environment.ContentRootPath,
                builder.DataSource);
        }

        var directory = Path.GetDirectoryName(builder.DataSource);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _connectionString = builder.ToString();
    }

    public SqliteConnection CreateConnection()
    {
        return new SqliteConnection(_connectionString);
    }
}