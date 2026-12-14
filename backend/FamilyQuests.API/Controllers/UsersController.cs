using Dapper;
using FamilyQuests.API.Data;
using FamilyQuests.API.DTOs;
using FamilyQuests.API.Models;
using FamilyQuests.API.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace FamilyQuests.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly DatabaseConnection _database;

    public UsersController(DatabaseConnection database)
    {
        _database = database;
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser(RegisterUserRequest request)
    {
        if (!Enum.TryParse<UserRole>(request.Role, true, out var role)
            || !Enum.IsDefined(role))
        {
            return BadRequest("Nieprawidłowa rola użytkownika.");
        }

        var user = new User
        {
            Login = request.Login,
            FirstName = request.FirstName,
            Role = role
        };

        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, request.Password);

        const string sql = """
            INSERT INTO Users (Login, FirstName, PasswordHash, Role)
            VALUES (@Login, @FirstName, @PasswordHash, @Role);

            SELECT last_insert_rowid();
            """;

        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        try
        {
            var id = await connection.ExecuteScalarAsync<int>(sql, new
            {
                user.Login,
                user.FirstName,
                user.PasswordHash,
                Role = user.Role.ToString()
            });

            return Ok(new { Id = id, Message = "Użytkownik został dodany." });
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            return Conflict("Użytkownik o takim loginie już istnieje.");
        }
    }

    [HttpDelete("{userId:int}")]
public async Task<IActionResult> DeleteUser(int userId)
{
    await using var connection = _database.CreateConnection();
    await connection.OpenAsync();

    await using var transaction = await connection.BeginTransactionAsync();

    try
    {
        // Sprawdzenie, czy użytkownik istnieje.
        var role = await connection.QuerySingleOrDefaultAsync<string>(
            """
            SELECT Role
            FROM Users
            WHERE Id = @UserId;
            """,
            new { UserId = userId },
            transaction
        );

        if (role == null)
            return NotFound("Nie znaleziono użytkownika.");

        // Sprawdzenie, czy użytkownik jest twórcą rodziny.
        var createdFamilyId = await connection.QuerySingleOrDefaultAsync<int?>(
            """
            SELECT Id
            FROM Families
            WHERE CreatedByUserId = @UserId;
            """,
            new { UserId = userId },
            transaction
        );

        // RODZIC - TWÓRCA RODZINY
        if (role == "Parent" && createdFamilyId != null)
        {
            var familyId = createdFamilyId.Value;

            // Pobranie wszystkich użytkowników należących do rodziny.
            var memberIds = (await connection.QueryAsync<int>(
                """
                SELECT UserId
                FROM FamilyMembers
                WHERE FamilyId = @FamilyId;
                """,
                new { FamilyId = familyId },
                transaction
            )).ToList();

            // Uwzględnienie twórcy, nawet jeśli nie ma wpisu w FamilyMembers.
            if (!memberIds.Contains(userId))
                memberIds.Add(userId);

            // Usunięcie historii wykonanych obowiązków.
            await connection.ExecuteAsync(
                """
                DELETE FROM ChoreHistory
                WHERE ChoreId IN (
                    SELECT Id FROM Chores WHERE FamilyId = @FamilyId
                );
                """,
                new { FamilyId = familyId },
                transaction
            );

            // Usunięcie historii wymiany nagród.
            await connection.ExecuteAsync(
                """
                DELETE FROM RewardRedemptions
                WHERE RewardId IN (
                    SELECT Id FROM Rewards WHERE FamilyId = @FamilyId
                );
                """,
                new { FamilyId = familyId },
                transaction
            );

            // Usunięcie transakcji punktowych członków rodziny.
            await connection.ExecuteAsync(
                """
                DELETE FROM PointsTransactions
                WHERE UserId IN @MemberIds;
                """,
                new { MemberIds = memberIds },
                transaction
            );

            // Usunięcie zaproszeń dotyczących rodziny i jej członków.
            await connection.ExecuteAsync(
                """
                DELETE FROM Invitations
                WHERE FamilyId = @FamilyId
                OR InvitedUserId IN @MemberIds
                OR InvitedByUserId IN @MemberIds;
                """,
                new { FamilyId = familyId, MemberIds = memberIds },
                transaction
            );

            // Usunięcie obowiązków i nagród.
            await connection.ExecuteAsync(
                """
                DELETE FROM Chores
                WHERE FamilyId = @FamilyId;

                DELETE FROM Rewards
                WHERE FamilyId = @FamilyId;
                """,
                new { FamilyId = familyId },
                transaction
            );

            // Usunięcie członkostwa i rodziny.
            await connection.ExecuteAsync(
                """
                DELETE FROM FamilyMembers
                WHERE FamilyId = @FamilyId;

                DELETE FROM Families
                WHERE Id = @FamilyId;
                """,
                new { FamilyId = familyId },
                transaction
            );

            // Usunięcie ewentualnych pozostałych odwołań
            // do użytkowników w polu CreatedByUserId.
            await connection.ExecuteAsync(
                """
                UPDATE PointsTransactions
                SET CreatedByUserId = NULL
                WHERE CreatedByUserId IN @MemberIds;
                """,
                new { MemberIds = memberIds },
                transaction
            );
        }
        // DZIECKO LUB RODZIC, KTÓRY NIE JEST TWÓRCĄ RODZINY
        else
        {
            // Dziecko - usunięcie historii obowiązków.
            if (role == "Child")
            {
                await connection.ExecuteAsync(
                    """
                    DELETE FROM ChoreHistory
                    WHERE ChildId = @UserId;

                    DELETE FROM RewardRedemptions
                    WHERE ChildId = @UserId;

                    DELETE FROM PointsTransactions
                    WHERE UserId = @UserId;
                    """,
                    new { UserId = userId },
                    transaction
                );
            }

            // Obowiązki przypisane do użytkownika stają się dostępne.
            await connection.ExecuteAsync(
                """
                UPDATE Chores
                SET AssignedToUserId = NULL
                WHERE AssignedToUserId = @UserId;
                """,
                new { UserId = userId },
                transaction
            );

            // Usunięcie zaproszeń wysłanych i otrzymanych.
            await connection.ExecuteAsync(
                """
                DELETE FROM Invitations
                WHERE InvitedUserId = @UserId
                OR InvitedByUserId = @UserId;
                """,
                new { UserId = userId },
                transaction
            );

            // Usunięcie członkostwa w rodzinie.
            await connection.ExecuteAsync(
                """
                DELETE FROM FamilyMembers
                WHERE UserId = @UserId;
                """,
                new { UserId = userId },
                transaction
            );

            // Pozostałe transakcje nie powinny wskazywać
            // na usuwanego użytkownika jako autora.
            await connection.ExecuteAsync(
                """
                UPDATE PointsTransactions
                SET CreatedByUserId = NULL
                WHERE CreatedByUserId = @UserId;
                """,
                new { UserId = userId },
                transaction
            );
        }

        // Usunięcie konta użytkownika.
        await connection.ExecuteAsync(
            """
            DELETE FROM Users
            WHERE Id = @UserId;
            """,
            new { UserId = userId },
            transaction
        );

        await transaction.CommitAsync();

        return Ok(new
        {
            Message = "Konto zostało usunięte."
        });
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
}