using System.Text;
using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using Dapper;

namespace BloodBankManagement.Repositories;

public interface IBloodRequestRepository
{
    Task<IReadOnlyList<BloodRequest>> SearchAsync(RequestSearchCriteria criteria);
    Task<BloodRequest?> GetAsync(int requestId);
    Task<int> CreateAsync(BloodRequest request);
    Task<bool> CancelAsync(int requestId);
    Task<IReadOnlyList<IssuedUnit>> GetIssuedUnitsAsync(int requestId);
}

public class BloodRequestRepository(ISqlConnectionFactory factory) : IBloodRequestRepository
{
    private const string Columns =
        "q.RequestId, q.RecipientId, r.FullName AS RecipientName, r.Hospital, q.BloodGroupId, g.Name AS BloodGroup, " +
        "q.ComponentId, c.Name AS Component, q.UnitsRequested, q.UnitsIssued, q.Urgency, q.Status, q.RequiredBy, q.Notes, q.RequestedOn";

    private const string From =
        " FROM dbo.BloodRequests q JOIN dbo.Recipients r ON r.RecipientId = q.RecipientId " +
        "JOIN dbo.BloodGroups g ON g.BloodGroupId = q.BloodGroupId JOIN dbo.BloodComponents c ON c.ComponentId = q.ComponentId";

    public async Task<IReadOnlyList<BloodRequest>> SearchAsync(RequestSearchCriteria c)
    {
        var sql = new StringBuilder("SELECT TOP (200) ").Append(Columns).Append(From).Append(" WHERE 1 = 1");

        if (!string.IsNullOrWhiteSpace(c.Status))  sql.Append(" AND q.Status = @Status");
        if (!string.IsNullOrWhiteSpace(c.Urgency)) sql.Append(" AND q.Urgency = @Urgency");
        if (c.OpenOnly) sql.Append(" AND q.Status IN ('Pending','PartiallyIssued')");

        sql.Append(" ORDER BY CASE WHEN q.Status IN ('Pending','PartiallyIssued') THEN 0 ELSE 1 END, " +
                   "CASE q.Urgency WHEN 'Emergency' THEN 0 WHEN 'Urgent' THEN 1 ELSE 2 END, q.RequiredBy, q.RequestId");

        await using var conn = factory.Create();
        return (await conn.QueryAsync<BloodRequest>(sql.ToString(), new { c.Status, c.Urgency })).AsList();
    }

    public async Task<BloodRequest?> GetAsync(int requestId)
    {
        await using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<BloodRequest>(
            "SELECT " + Columns + From + " WHERE q.RequestId = @requestId", new { requestId });
    }

    public async Task<int> CreateAsync(BloodRequest request)
    {
        // The request's blood group is taken from the recipient so the two can never disagree.
        const string sql = @"
INSERT INTO dbo.BloodRequests (RecipientId, BloodGroupId, ComponentId, UnitsRequested, Urgency, RequiredBy, Notes)
OUTPUT INSERTED.RequestId
SELECT r.RecipientId, r.BloodGroupId, @ComponentId, @UnitsRequested, @Urgency, @RequiredBy, @Notes
FROM dbo.Recipients r
WHERE r.RecipientId = @RecipientId AND r.IsActive = 1;";

        await using var conn = factory.Create();
        var id = await conn.ExecuteScalarAsync<int?>(sql, request);
        return id ?? throw new BusinessRuleException("Recipient was not found or is inactive.");
    }

    public async Task<bool> CancelAsync(int requestId)
    {
        await using var conn = factory.Create();
        return await conn.ExecuteAsync(
            "UPDATE dbo.BloodRequests SET Status = 'Cancelled' WHERE RequestId = @requestId AND Status = 'Pending' AND UnitsIssued = 0",
            new { requestId }) > 0;
    }

    public async Task<IReadOnlyList<IssuedUnit>> GetIssuedUnitsAsync(int requestId)
    {
        const string sql = @"
SELECT u.UnitId, u.UnitNumber, g.Name AS BloodGroup, c.Name AS Component, u.ExpiryDate, s.IssuedBy, s.IssuedOn
FROM dbo.StockIssues s
JOIN dbo.BloodUnits u ON u.UnitId = s.UnitId
JOIN dbo.BloodGroups g ON g.BloodGroupId = u.BloodGroupId
JOIN dbo.BloodComponents c ON c.ComponentId = u.ComponentId
WHERE s.RequestId = @requestId
ORDER BY s.IssuedOn, u.UnitId;";

        await using var conn = factory.Create();
        return (await conn.QueryAsync<IssuedUnit>(sql, new { requestId })).AsList();
    }
}
