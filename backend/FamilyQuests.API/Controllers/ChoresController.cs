
using Dapper;
using Microsoft.AspNetCore.Mvc;
using FamilyQuests.API.Data;
using FamilyQuests.API.DTOs;
using FamilyQuests.API.Models;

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

    [HttpPost("{choreId:int}/complete")]
    public async Task<IActionResult> CompleteChore(
        int choreId,
        CompleteChoreRequest request)
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            // Pobranie obowiązku.
            const string choreSql = """
                SELECT *
                FROM Chores
                WHERE Id = @ChoreId;
                """;

            var chore = await connection.QuerySingleOrDefaultAsync<Chore>(
                choreSql,
                new { ChoreId = choreId },
                transaction
            );

            if (chore == null)
                return NotFound("Nie znaleziono obowiązku.");

            if (!chore.IsActive)
                return BadRequest("Ten obowiązek został już zrealizowany.");

            if (chore.AssignedToUserId != request.ChildId)
                return BadRequest("Ten obowiązek nie jest przypisany do tego dziecka.");

            // Sprawdzenie, czy użytkownik jest dzieckiem należącym do rodziny.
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
                    request.ChildId,
                    chore.FamilyId
                },
                transaction
            );

            if (childExists == 0)
                return BadRequest("Dziecko nie należy do rodziny tego obowiązku.");

            // Dezaktywacja obowiązku.
            const string updateSql = """
                UPDATE Chores
                SET IsActive = 0
                WHERE Id = @ChoreId
                AND IsActive = 1;
                """;

            var updated = await connection.ExecuteAsync(
                updateSql,
                new { ChoreId = choreId },
                transaction
            );

            if (updated == 0)
                return BadRequest("Nie udało się zrealizować obowiązku.");

            // Dodanie wpisu do historii wykonanych obowiązków.
            const string historySql = """
                INSERT INTO ChoreHistory (
                    ChoreId,
                    ChildId,
                    ChoreName,
                    Points
                )
                VALUES (
                    @ChoreId,
                    @ChildId,
                    @ChoreName,
                    @Points
                );
                """;

            await connection.ExecuteAsync(
                historySql,
                new
                {
                    ChoreId = chore.Id,
                    request.ChildId,
                    ChoreName = chore.Name,
                    chore.Points
                },
                transaction
            );

            // Dodanie dodatniej transakcji punktowej.
            const string pointsSql = """
                INSERT INTO PointsTransactions (
                    UserId,
                    Points,
                    Description
                )
                VALUES (
                    @ChildId,
                    @Points,
                    @Description
                );
                """;

            await connection.ExecuteAsync(
                pointsSql,
                new
                {
                    request.ChildId,
                    chore.Points,
                    Description = $"Wykonanie obowiązku: {chore.Name}"
                },
                transaction
            );

            // Ponowne obliczenie aktualnej liczby punktów dziecka.
            const string balanceSql = """
                SELECT COALESCE(SUM(Points), 0)
                FROM PointsTransactions
                WHERE UserId = @ChildId;
                """;

            var currentPoints = await connection.ExecuteScalarAsync<int>(
                balanceSql,
                new { request.ChildId },
                transaction
            );

            await transaction.CommitAsync();

            return Ok(new
            {
                Message = "Obowiązek został zrealizowany.",
                PointsEarned = chore.Points,
                CurrentPoints = currentPoints
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
