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
}