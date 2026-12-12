
using Dapper;
using Microsoft.AspNetCore.Mvc;
using FamilyQuests.API.Data;

namespace FamilyQuests.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RewardRedemptionsController : ControllerBase
{
    private readonly DatabaseConnection _database;

    public RewardRedemptionsController(DatabaseConnection database)
    {
        _database = database;
    }

    [HttpPost]
    public async Task<IActionResult> RedeemReward(RedeemRewardRequest request)
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            // Pobranie nagrody.
            const string rewardSql = """
                SELECT Id, Name, Points, FamilyId
                FROM Rewards
                WHERE Id = @RewardId
                AND IsActive = 1;
                """;

            var reward = await connection.QuerySingleOrDefaultAsync<RewardInfo>(
                rewardSql,
                new { request.RewardId },
                transaction
            );

            if (reward == null)
                return NotFound(new { Message = "Nie znaleziono aktywnej nagrody." });

            // Sprawdzenie, czy użytkownik jest dzieckiem z tej samej rodziny.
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
                new { request.ChildId, reward.FamilyId },
                transaction
            );

            if (childExists == 0)
                return BadRequest(new { Message = "Nie możesz wymienić tej nagrody." });

            // Sprawdzenie aktualnego salda punktów.
            const string pointsSql = """
                SELECT COALESCE(SUM(Points), 0)
                FROM PointsTransactions
                WHERE UserId = @ChildId;
                """;

            var currentPoints = await connection.ExecuteScalarAsync<int>(
                pointsSql,
                new { request.ChildId },
                transaction
            );

            if (currentPoints < reward.Points)
                return BadRequest(new { Message = "Nie masz wystarczającej liczby punktów." });

            // Dodanie wymienionej nagrody ze statusem oczekiwania.
            const string redemptionSql = """
                INSERT INTO RewardRedemptions
                    (RewardId, ChildId, PointsSpent, Status)
                VALUES
                    (@RewardId, @ChildId, @PointsSpent, 'Pending');
                SELECT last_insert_rowid();
                """;

            var redemptionId = await connection.ExecuteScalarAsync<int>(
                redemptionSql,
                new
                {
                    request.RewardId,
                    request.ChildId,
                    PointsSpent = reward.Points
                },
                transaction
            );

            // Odjęcie punktów z konta dziecka.
            const string transactionSql = """
                INSERT INTO PointsTransactions
                    (UserId, Points, Description, CreatedByUserId)
                VALUES
                    (@ChildId, @Points, @Description, @ChildId);
                """;

            await connection.ExecuteAsync(
                transactionSql,
                new
                {
                    request.ChildId,
                    Points = -reward.Points,
                    Description = $"Wymiana nagrody: {reward.Name}"
                },
                transaction
            );

            // Pobranie nowego salda.
            var newPoints = await connection.ExecuteScalarAsync<int>(
                pointsSql,
                new { request.ChildId },
                transaction
            );

            await transaction.CommitAsync();

            return Ok(new
            {
                Message = "Nagroda została wymieniona.",
                RedemptionId = redemptionId,
                PointsSpent = reward.Points,
                CurrentPoints = newPoints
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private class RewardInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Points { get; set; }
        public int FamilyId { get; set; }
    }
}

public class RedeemRewardRequest
{
    public int RewardId { get; set; }
    public int ChildId { get; set; }
}
