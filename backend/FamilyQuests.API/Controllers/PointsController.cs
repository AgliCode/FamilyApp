
using Dapper;
using Microsoft.AspNetCore.Mvc;
using FamilyQuests.API.Data;

namespace FamilyQuests.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PointsController : ControllerBase
{
    private readonly DatabaseConnection _database;

    public PointsController(DatabaseConnection database)
    {
        _database = database;
    }

    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetPoints(int userId)
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        const string userSql = """
            SELECT COUNT(*)
            FROM Users
            WHERE Id = @UserId
            AND Role = 'Child';
            """;

        var userExists = await connection.ExecuteScalarAsync<int>(
            userSql,
            new { UserId = userId }
        );

        if (userExists == 0)
            return NotFound("Nie znaleziono dziecka.");

        const string sql = """
            SELECT COALESCE(SUM(Points), 0)
            FROM PointsTransactions
            WHERE UserId = @UserId;
            """;

        var currentPoints = await connection.ExecuteScalarAsync<int>(
            sql,
            new { UserId = userId }
        );

        return Ok(new
        {
            CurrentPoints = currentPoints
        });
    }
}
