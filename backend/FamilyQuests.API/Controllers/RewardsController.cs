using Dapper;
using Microsoft.AspNetCore.Mvc;
using FamilyQuests.API.Data;
using FamilyQuests.API.DTOs;

namespace FamilyQuests.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RewardsController : ControllerBase
{
    private readonly DatabaseConnection _database;

    public RewardsController(DatabaseConnection database)
    {
        _database = database;
    }

    [HttpPost]
    public async Task<IActionResult> CreateReward(
        CreateRewardRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Nazwa nagrody jest wymagana." });
        }

        if (request.Points <= 0)
        {
            return BadRequest(new { message = "Liczba punktów musi być większa od zera." });
        }

        using var connection = _database.CreateConnection();

        // Pobranie rodziny rodzica.
        const string familySql = """
            SELECT fm.FamilyId
            FROM FamilyMembers fm
            JOIN Users u ON u.Id = fm.UserId
            WHERE u.Id = @UserId
            AND u.Role = 'Parent';
            """;

        var familyId = await connection.QuerySingleOrDefaultAsync<int?>(
            familySql,
            new { UserId = request.CreatedByUserId }
        );

        if (familyId == null)
        {
            return BadRequest(new
            {
                message = "Nie znaleziono rodziny użytkownika lub użytkownik nie jest rodzicem."
            });
        }

        // Dodanie nagrody.
        const string insertSql = """
            INSERT INTO Rewards (
                Name,
                Description,
                Points,
                FamilyId
            )
            VALUES (
                @Name,
                @Description,
                @Points,
                @FamilyId
            );

            SELECT last_insert_rowid();
            """;

        var rewardId = await connection.ExecuteScalarAsync<int>(
            insertSql,
            new
            {
                request.Name,
                request.Description,
                request.Points,
                FamilyId = familyId
            }
        );

        return Ok(new
        {
            id = rewardId,
            message = "Nagroda została dodana."
        });
    }

    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetRewards(int userId)
    {
        using var connection = _database.CreateConnection();

        const string sql = """
            SELECT
                r.Id,
                r.Name,
                r.Description,
                r.Points,
                r.FamilyId,
                r.IsActive
            FROM Rewards r
            JOIN FamilyMembers fm ON fm.FamilyId = r.FamilyId
            WHERE fm.UserId = @UserId
            AND r.IsActive = 1
            ORDER BY r.Id DESC;
            """;

        var rewards = await connection.QueryAsync(sql, new { UserId = userId });

        return Ok(rewards);
    }
}