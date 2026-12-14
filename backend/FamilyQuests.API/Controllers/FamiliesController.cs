
using Dapper;
using FamilyQuests.API.Data;
using FamilyQuests.API.DTOs;
using FamilyQuests.API.Enums;
using FamilyQuests.API.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyQuests.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FamiliesController : ControllerBase
{
    private readonly DatabaseConnection _database;

    public FamiliesController(DatabaseConnection database)
    {
        _database = database;
    }

    [HttpPost]
    public async Task<IActionResult> CreateFamily(CreateFamilyRequest request)
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();

        // Sprawdzenie, czy użytkownik istnieje i jest rodzicem.
        const string userSql = """
            SELECT Role
            FROM Users
            WHERE Id = @UserId;
            """;

        var role = await connection.QuerySingleOrDefaultAsync<string>(
            userSql,
            new { UserId = request.CreatedByUserId },
            transaction);

        if (role != UserRole.Parent.ToString())
        {
            return BadRequest("Rodzinę może utworzyć tylko rodzic.");
        }

        // Sprawdzenie, czy rodzic nie należy już do innej rodziny.
        const string memberSql = """
            SELECT COUNT(*)
            FROM FamilyMembers
            WHERE UserId = @UserId;
            """;

        var isMember = await connection.ExecuteScalarAsync<int>(
            memberSql,
            new { UserId = request.CreatedByUserId },
            transaction);

        if (isMember > 0)
        {
            return Conflict("Użytkownik należy już do rodziny.");
        }

        // Utworzenie rodziny.
        const string familySql = """
            INSERT INTO Families (Name, CreatedByUserId)
            VALUES (@Name, @CreatedByUserId);

            SELECT last_insert_rowid();
            """;

        var familyId = await connection.ExecuteScalarAsync<int>(
            familySql,
            request,
            transaction);

        // Dodanie rodzica do rodziny.
        const string memberInsertSql = """
            INSERT INTO FamilyMembers (FamilyId, UserId)
            VALUES (@FamilyId, @UserId);
            """;

        await connection.ExecuteAsync(
            memberInsertSql,
            new
            {
                FamilyId = familyId,
                UserId = request.CreatedByUserId
            },
            transaction);

        transaction.Commit();

        return Ok(new
        {
            Id = familyId,
            Name = request.Name,
            CreatedByUserId = request.CreatedByUserId,
            Message = "Rodzina została utworzona."
        });
    }


[HttpGet("user/{userId:int}")]
public async Task<IActionResult> GetUserFamily(int userId)
{
    await using var connection = _database.CreateConnection();
    await connection.OpenAsync();

    // Pobranie rodziny użytkownika.
    const string familySql = """
        SELECT f.Id, f.Name, f.CreatedByUserId
        FROM Families f
        INNER JOIN FamilyMembers fm ON fm.FamilyId = f.Id
        WHERE fm.UserId = @UserId;
        """;

    var family = await connection.QuerySingleOrDefaultAsync<Family>(
        familySql,
        new { UserId = userId });

    if (family == null)
    {
        return Ok(new
        {
            HasFamily = false
        });
    }

    // Pobranie członków rodziny.
    const string membersSql = """
        SELECT u.Id, u.FirstName, u.Login, u.Role
        FROM FamilyMembers fm
        INNER JOIN Users u ON u.Id = fm.UserId
        WHERE fm.FamilyId = @FamilyId;
        """;

    var members = await connection.QueryAsync(
        membersSql,
        new { FamilyId = family.Id });

    return Ok(new
    {
        HasFamily = true,
        Family = new
        {
            family.Id,
            family.Name,
            family.CreatedByUserId
        },
        Members = members
    });
}


[HttpGet("{familyId:int}/available-users/{parentId:int}")]
public async Task<IActionResult> GetAvailableUsers(int familyId, int parentId)
{
    await using var connection = _database.CreateConnection();
    await connection.OpenAsync();

    const string sql = """
        SELECT u.Id, u.Login, u.FirstName
        FROM Users u
        WHERE u.Id != @ParentId

        AND NOT EXISTS (
            SELECT 1
            FROM FamilyMembers fm
            WHERE fm.UserId = u.Id
        )

        AND NOT EXISTS (
            SELECT 1
            FROM Invitations i
            WHERE i.FamilyId = @FamilyId
            AND i.InvitedUserId = u.Id
            AND i.Status = 'Pending'
        )

        ORDER BY u.FirstName;
        """;

    var users = await connection.QueryAsync(
        sql,
        new
        {
            FamilyId = familyId,
            ParentId = parentId
        });

    return Ok(users);
}


[HttpPost("{familyId:int}/invitations")]
public async Task<IActionResult> SendInvitation(
    int familyId,
    CreateInvitationRequest request)
{
    await using var connection = _database.CreateConnection();
    await connection.OpenAsync();

    // Sprawdzenie, czy zapraszający jest rodzicem należącym do tej rodziny.
    const string parentSql = """
        SELECT COUNT(*)
        FROM FamilyMembers fm
        JOIN Users u ON u.Id = fm.UserId
        WHERE fm.FamilyId = @FamilyId
        AND fm.UserId = @ParentId
        AND u.Role = 'Parent';
        """;

    var isParent = await connection.ExecuteScalarAsync<int>(
        parentSql,
        new
        {
            FamilyId = familyId,
            ParentId = request.InvitedByUserId
        });

    if (isParent == 0)
    {
        return BadRequest("Nie możesz wysyłać zaproszeń do tej rodziny.");
    }

    // Sprawdzenie, czy zapraszany użytkownik istnieje i nie należy do rodziny.
    const string userSql = """
        SELECT COUNT(*)
        FROM Users u
        WHERE u.Id = @UserId
        AND NOT EXISTS (
            SELECT 1
            FROM FamilyMembers fm
            WHERE fm.UserId = u.Id
        );
        """;

    var canInvite = await connection.ExecuteScalarAsync<int>(
        userSql,
        new { UserId = request.InvitedUserId });

    if (canInvite == 0)
    {
        return BadRequest("Ten użytkownik nie istnieje lub należy już do rodziny.");
    }

    // Sprawdzenie, czy nie ma już oczekującego zaproszenia.
    const string invitationSql = """
        SELECT COUNT(*)
        FROM Invitations
        WHERE FamilyId = @FamilyId
        AND InvitedUserId = @UserId
        AND Status = 'Pending';
        """;

    var hasPendingInvitation = await connection.ExecuteScalarAsync<int>(
        invitationSql,
        new
        {
            FamilyId = familyId,
            UserId = request.InvitedUserId
        });

    if (hasPendingInvitation > 0)
    {
        return BadRequest("Zaproszenie dla tego użytkownika już oczekuje na odpowiedź.");
    }

    // Zapisanie zaproszenia.
    const string insertSql = """
        INSERT INTO Invitations (FamilyId, InvitedUserId, InvitedByUserId)
        VALUES (@FamilyId, @UserId, @ParentId);

        SELECT last_insert_rowid();
        """;

    var invitationId = await connection.ExecuteScalarAsync<int>(
        insertSql,
        new
        {
            FamilyId = familyId,
            UserId = request.InvitedUserId,
            ParentId = request.InvitedByUserId
        });

    return Ok(new
    {
        Id = invitationId,
        Message = "Zaproszenie zostało wysłane.",
        Status = "Pending"
    });
}


[HttpGet("user/{userId:int}/invitations")]
public async Task<IActionResult> GetUserInvitations(int userId)
{
    await using var connection = _database.CreateConnection();
    await connection.OpenAsync();

    const string sql = """
        SELECT
            i.Id,
            i.FamilyId,
            f.Name AS FamilyName,
            i.InvitedByUserId,
            u.FirstName AS InvitedByFirstName,
            i.Status,
            i.CreatedAt
        FROM Invitations i
        JOIN Families f ON f.Id = i.FamilyId
        JOIN Users u ON u.Id = i.InvitedByUserId
        WHERE i.InvitedUserId = @UserId
        AND i.Status = 'Pending'
        ORDER BY i.CreatedAt DESC;
        """;

    var invitations = await connection.QueryAsync(
        sql,
        new { UserId = userId });

    return Ok(invitations);
}


[HttpPut("invitations/{invitationId:int}/response")]
public async Task<IActionResult> RespondToInvitation(
    int invitationId,
    RespondToInvitationRequest request)
{
    await using var connection = _database.CreateConnection();
    await connection.OpenAsync();

    using var transaction = connection.BeginTransaction();

    // Sprawdzenie, czy zaproszenie istnieje, należy do użytkownika
    // i nadal oczekuje na odpowiedź.
    const string invitationSql = """
        SELECT COUNT(*)
        FROM Invitations
        WHERE Id = @InvitationId
        AND InvitedUserId = @UserId
        AND Status = 'Pending';
        """;

    var invitationExists = await connection.ExecuteScalarAsync<int>(
        invitationSql,
        new
        {
            InvitationId = invitationId,
            UserId = request.UserId
        },
        transaction);

    if (invitationExists == 0)
        return NotFound("Nie znaleziono oczekującego zaproszenia.");

    if (request.Accept)
    {
        // Sprawdzenie, czy użytkownik nie należy już do innej rodziny.
        const string membershipSql = """
            SELECT COUNT(*)
            FROM FamilyMembers
            WHERE UserId = @UserId;
            """;

        var alreadyInFamily = await connection.ExecuteScalarAsync<int>(
            membershipSql,
            new { UserId = request.UserId },
            transaction);

        if (alreadyInFamily > 0)
            return BadRequest("Użytkownik należy już do innej rodziny.");

        // Pobranie rodziny, do której użytkownik został zaproszony.
        const string familySql = """
            SELECT FamilyId
            FROM Invitations
            WHERE Id = @InvitationId;
            """;

        var familyId = await connection.ExecuteScalarAsync<int>(
            familySql,
            new { InvitationId = invitationId },
            transaction);

        // Dodanie użytkownika do rodziny.
        const string insertSql = """
            INSERT INTO FamilyMembers (FamilyId, UserId)
            VALUES (@FamilyId, @UserId);
            """;

        await connection.ExecuteAsync(
            insertSql,
            new
            {
                FamilyId = familyId,
                UserId = request.UserId
            },
            transaction);
    }

    // Zmiana statusu zaproszenia.
    const string updateSql = """
        UPDATE Invitations
        SET Status = @Status
        WHERE Id = @InvitationId;
        """;

    await connection.ExecuteAsync(
        updateSql,
        new
        {
            Status = request.Accept ? "Accepted" : "Rejected",
            InvitationId = invitationId
        },
        transaction);

    transaction.Commit();

    return Ok(new
    {
        Message = request.Accept
            ? "Zaproszenie zostało zaakceptowane."
            : "Zaproszenie zostało odrzucone.",
        Status = request.Accept ? "Accepted" : "Rejected"
    });
}


}
