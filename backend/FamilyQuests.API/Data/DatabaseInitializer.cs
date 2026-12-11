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
            CREATE TABLE IF NOT EXISTS Families (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                CreatedByUserId INTEGER NOT NULL,
                FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id)
            );

            CREATE TABLE IF NOT EXISTS FamilyMembers (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FamilyId INTEGER NOT NULL,
                UserId INTEGER NOT NULL UNIQUE,
                FOREIGN KEY (FamilyId) REFERENCES Families(Id),
                FOREIGN KEY (UserId) REFERENCES Users(Id),
                UNIQUE (FamilyId, UserId)
            );


            CREATE TABLE IF NOT EXISTS Invitations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FamilyId INTEGER NOT NULL,
                InvitedUserId INTEGER NOT NULL,
                InvitedByUserId INTEGER NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Pending'
                    CHECK (Status IN ('Pending', 'Accepted', 'Rejected')),
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,

                FOREIGN KEY (FamilyId) REFERENCES Families(Id),
                FOREIGN KEY (InvitedUserId) REFERENCES Users(Id),
                FOREIGN KEY (InvitedByUserId) REFERENCES Users(Id)
            );

        """;

        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await connection.ExecuteAsync(sql);
    }
}