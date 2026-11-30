using Dapper;
namespace FamilyQuests.API.Data;

public class DatabaseInitializer
{
    private readonly DatabaseConnection _database;

    public DatabaseInitializer(DatabaseConnection database)
    {
        _database = database;
    }

    public async Task InitializeAsync()
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Login TEXT NOT NULL UNIQUE,
                FirstName TEXT NOT NULL,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL CHECK (Role IN ('Parent', 'Child'))
            );
            """;

        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await connection.ExecuteAsync(sql);
    }
}