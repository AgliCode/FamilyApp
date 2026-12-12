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

            CREATE TABLE IF NOT EXISTS Chores (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                Points INTEGER NOT NULL CHECK (Points >= 0),
                FamilyId INTEGER NOT NULL,
                AssignedToUserId INTEGER,
                CreatedByUserId INTEGER NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                Frequency TEXT NOT NULL DEFAULT 'Once'
                    CHECK (Frequency IN ('Once', 'Daily', 'Weekly', 'Monthly')),

                FOREIGN KEY (FamilyId) REFERENCES Families(Id),
                FOREIGN KEY (AssignedToUserId) REFERENCES Users(Id),
                FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id)
            );

            CREATE TABLE IF NOT EXISTS ChoreHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ChoreId INTEGER NOT NULL,
                ChildId INTEGER NOT NULL,
                ChoreName TEXT NOT NULL,
                Points INTEGER NOT NULL,
                CompletedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,

                FOREIGN KEY (ChoreId) REFERENCES Chores(Id),
                FOREIGN KEY (ChildId) REFERENCES Users(Id)
            );

            CREATE TABLE IF NOT EXISTS Rewards (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                Points INTEGER NOT NULL CHECK (Points > 0),
                FamilyId INTEGER NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,

                FOREIGN KEY (FamilyId) REFERENCES Families(Id)
            );

            CREATE TABLE IF NOT EXISTS RewardRedemptions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RewardId INTEGER NOT NULL,
                ChildId INTEGER NOT NULL,
                PointsSpent INTEGER NOT NULL CHECK (PointsSpent > 0),
                Status TEXT NOT NULL DEFAULT 'Pending'
                    CHECK (Status IN ('Pending', 'Approved', 'Rejected')),
                RequestedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CompletedAt TEXT,

                FOREIGN KEY (RewardId) REFERENCES Rewards(Id),
                FOREIGN KEY (ChildId) REFERENCES Users(Id)
            );

            CREATE TABLE IF NOT EXISTS PointsTransactions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Points INTEGER NOT NULL CHECK (Points <> 0),
                Description TEXT NOT NULL,
                CreatedByUserId INTEGER,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,

                FOREIGN KEY (UserId) REFERENCES Users(Id),
                FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id)
            );

        """;

        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await connection.ExecuteAsync(sql);
    }
}