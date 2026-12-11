
using Dapper;
using Microsoft.AspNetCore.Mvc;
using FamilyQuests.API.Data;
using FamilyQuests.API.DTOs;

namespace FamilyQuests.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChoresController : ControllerBase
{
    private readonly DatabaseConnection _database;

    public ChoresController(DatabaseConnection database)
    {
        _database = database;
    }

    [HttpPost]
    public async Task<IActionResult> CreateChore(CreateChoreRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Nazwa zadania jest wymagana.");

        if (request.Points < 0)
            return BadRequest("Liczba punktów nie może być ujemna.");

        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        // Sprawdzenie, czy użytkownik jest rodzicem i należy do rodziny.
        const string familySql = """
            SELECT fm.FamilyId
            FROM FamilyMembers fm
            JOIN Users u ON u.Id = fm.UserId
            WHERE fm.UserId = @UserId
            AND u.Role = 'Parent';
            """;

        var familyId = await connection.QuerySingleOrDefaultAsync<int?>(
            familySql,
            new { UserId = request.CreatedByUserId });

        if (familyId == null)
            return BadRequest("Rodzic nie należy do żadnej rodziny.");

        // Jeśli rodzic wskazał dziecko, sprawdzamy jego przynależność do rodziny.
        if (request.AssignedToUserId != null)
        {
            const string childSql = """
                SELECT COUNT(*)
                FROM FamilyMembers fm
                JOIN Users u ON u.Id = fm.UserId
                WHERE fm.UserId = @ChildId
                AND fm.FamilyId = @FamilyId
                AND u.Role = 'Child';
                """;

            var childExists = await connection.ExecuteScalarAsync<int>(
                childSql,
                new
                {
                    ChildId = request.AssignedToUserId,
                    FamilyId = familyId
                });

            if (childExists == 0)
                return BadRequest("Wybrane dziecko nie należy do tej rodziny.");
        }

        const string insertSql = """
            INSERT INTO Chores (
                Name,
                Description,
                Points,
                FamilyId,
                AssignedToUserId,
                CreatedByUserId,
                Frequency
            )
            VALUES (
                @Name,
                @Description,
                @Points,
                @FamilyId,
                @AssignedToUserId,
                @CreatedByUserId,
                'Once'
            );

            SELECT last_insert_rowid();
            """;

        var choreId = await connection.QuerySingleAsync<int>(
            insertSql,
            new
            {
                Name = request.Name.Trim(),
                Description = request.Description,
                request.Points,
                FamilyId = familyId,
                request.AssignedToUserId,
                request.CreatedByUserId
            });

        return Ok(new
        {
            Id = choreId,
            Message = "Zadanie zostało dodane."
        });
    }

    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetChores(int userId)
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
            SELECT
                c.Id,
                c.Name,
                c.Description,
                c.Points,
                c.Frequency,
                c.FamilyId,
                c.AssignedToUserId,
                c.CreatedByUserId,
                c.IsActive,
                assignedUser.FirstName AS AssignedToFirstName
            FROM Chores c
            JOIN FamilyMembers fm ON fm.FamilyId = c.FamilyId
            JOIN Users u ON u.Id = fm.UserId
            LEFT JOIN Users assignedUser ON assignedUser.Id = c.AssignedToUserId
            WHERE u.Id = @UserId
            AND (
                u.Role = 'Parent'
                OR (
                    u.Role = 'Child'
                    AND c.IsActive = 1
                    AND (
                        c.AssignedToUserId IS NULL
                        OR c.AssignedToUserId = @UserId
                    )
                )
            )
            ORDER BY c.Id DESC;
            """;

        var chores = await connection.QueryAsync(sql, new { UserId = userId });

        return Ok(chores);
    }
}
