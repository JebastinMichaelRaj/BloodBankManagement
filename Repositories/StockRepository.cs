using System.Data;
using System.Text;
using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using Dapper;
using Microsoft.Data.SqlClient;

namespace BloodBankManagement.Repositories;

public interface IStockRepository
{
    Task<IReadOnlyList<StockSummaryRow>> GetStockSummaryAsync(DateTime today, int expiringSoonDays);
    Task<IReadOnlyList<BloodUnit>> SearchUnitsAsync(UnitSearchCriteria criteria, DateTime today, int expiringSoonDays);
    Task<int> RecordDonationAsync(int donorId, int componentId, int volumeMl, DateTime donationDate, string? notes);
    Task<IReadOnlyList<IssuedUnit>> IssueUnitsAsync(int requestId, int units, string issuedBy, int? sourceGroupId);
    Task<int> ExpireOverdueUnitsAsync();
}

public class StockRepository(ISqlConnectionFactory factory) : IStockRepository
{
    public async Task<IReadOnlyList<StockSummaryRow>> GetStockSummaryAsync(DateTime today, int expiringSoonDays)
    {
        const string sql = @"
SELECT g.BloodGroupId, g.Name AS BloodGroup, c.ComponentId, c.Name AS Component,
       COUNT(u.UnitId) AS Available,
       COALESCE(SUM(CASE WHEN u.ExpiryDate <= DATEADD(DAY, @Soon, @Today) THEN 1 ELSE 0 END), 0) AS ExpiringSoon
FROM dbo.BloodGroups g
CROSS JOIN dbo.BloodComponents c
LEFT JOIN dbo.BloodUnits u
       ON u.BloodGroupId = g.BloodGroupId AND u.ComponentId = c.ComponentId
      AND u.Status = 'Available' AND u.ExpiryDate >= @Today
GROUP BY g.BloodGroupId, g.Name, c.ComponentId, c.Name
ORDER BY g.BloodGroupId, c.ComponentId;";

        await using var conn = factory.Create();
        return (await conn.QueryAsync<StockSummaryRow>(sql, new { Today = today.Date, Soon = expiringSoonDays })).AsList();
    }

    public async Task<IReadOnlyList<BloodUnit>> SearchUnitsAsync(UnitSearchCriteria c, DateTime today, int expiringSoonDays)
    {
        // Status is "effective": an Available unit past its expiry date is reported as Expired.
        var sql = new StringBuilder(@"
SELECT TOP (500) u.UnitId, u.UnitNumber, g.Name AS BloodGroup, cp.Name AS Component, u.CollectedOn, u.ExpiryDate,
       CASE WHEN u.Status = 'Available' AND u.ExpiryDate < @Today THEN 'Expired' ELSE u.Status END AS Status
FROM dbo.BloodUnits u
JOIN dbo.BloodGroups g ON g.BloodGroupId = u.BloodGroupId
JOIN dbo.BloodComponents cp ON cp.ComponentId = u.ComponentId
WHERE 1 = 1");

        switch (c.Status)
        {
            case UnitStatuses.Available:
                sql.Append(" AND u.Status = 'Available' AND u.ExpiryDate >= @Today"); break;
            case UnitStatuses.Expired:
                sql.Append(" AND (u.Status = 'Expired' OR (u.Status = 'Available' AND u.ExpiryDate < @Today))"); break;
            case UnitStatuses.Issued:
            case UnitStatuses.Discarded:
                sql.Append(" AND u.Status = @Status"); break;
        }
        if (c.BloodGroupId.HasValue) sql.Append(" AND u.BloodGroupId = @GroupId");
        if (c.ComponentId.HasValue)  sql.Append(" AND u.ComponentId = @ComponentId");
        if (c.ExpiringSoonOnly)
            sql.Append(" AND u.Status = 'Available' AND u.ExpiryDate >= @Today AND u.ExpiryDate <= DATEADD(DAY, @Soon, @Today)");

        sql.Append(" ORDER BY u.ExpiryDate, u.UnitId");

        await using var conn = factory.Create();
        return (await conn.QueryAsync<BloodUnit>(sql.ToString(), new
        {
            Today = today.Date,
            Soon = expiringSoonDays,
            c.Status,
            GroupId = c.BloodGroupId,
            c.ComponentId
        })).AsList();
    }

    public async Task<int> RecordDonationAsync(int donorId, int componentId, int volumeMl, DateTime donationDate, string? notes)
    {
        await using var conn = factory.Create();
        try
        {
            return await conn.ExecuteScalarAsync<int>("dbo.usp_RecordDonation",
                new { DonorId = donorId, ComponentId = componentId, VolumeMl = volumeMl, DonationDate = donationDate.Date, Notes = notes },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (SqlErrorTranslator.IsBusinessError(ex))
        {
            throw SqlErrorTranslator.ToBusinessException(ex);
        }
    }

    public async Task<IReadOnlyList<IssuedUnit>> IssueUnitsAsync(int requestId, int units, string issuedBy, int? sourceGroupId)
    {
        await using var conn = factory.Create();
        try
        {
            return (await conn.QueryAsync<IssuedUnit>("dbo.usp_IssueUnits",
                new { RequestId = requestId, Units = units, IssuedBy = issuedBy, SourceGroupId = sourceGroupId },
                commandType: CommandType.StoredProcedure)).AsList();
        }
        catch (SqlException ex) when (SqlErrorTranslator.IsBusinessError(ex))
        {
            throw SqlErrorTranslator.ToBusinessException(ex);
        }
    }

    public async Task<int> ExpireOverdueUnitsAsync()
    {
        await using var conn = factory.Create();
        return await conn.ExecuteScalarAsync<int>("dbo.usp_ExpireUnits", commandType: CommandType.StoredProcedure);
    }
}
