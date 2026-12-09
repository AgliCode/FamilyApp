
using Dapper;
using FamilyQuests.API.Data;
using FamilyQuests.API.DTOs;
using FamilyQuests.API.Enums;
using FamilyQuests.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FamilyQuests.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly DatabaseConnection _database;

    public AuthController(DatabaseConnection database)
    {
        _database = database;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        const string sql = """
            SELECT Id, Login, FirstName, PasswordHash, Role
            FROM Users
            WHERE Login = @Login;
            """;

        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        var user = await connection.QuerySingleOrDefaultAsync<User>(
            sql,
            new { request.Login });

        if (user == null)
        {
            return Unauthorized("Nieprawidłowy login lub hasło.");
        }

        var passwordHasher = new PasswordHasher<User>();

        var result = passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized("Nieprawidłowy login lub hasło.");
        }

        return Ok(new
        {
            user.Id,
            user.Login,
            user.FirstName,
            Role = user.Role.ToString()
        });
    }
}
