using System.Data;
using System.Text;
using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using Dapper;
using Microsoft.Data.SqlClient;

namespace BloodBankManagement.Repositories;

public interface IDonorRepository
{
    Task<IReadOnlyList<Donor>> SearchAsync(DonorSearchCriteria criteria, DateTime today);
    Task<Donor?> GetAsync(int donorId);
    Task<int> CreateAsync(Donor donor);
    Task<bool> UpdateAsync(Donor donor);
    Task<IReadOnlyList<DonationHistoryItem>> GetDonationHistoryAsync(int donorId);
}

public class DonorRepository(ISqlConnectionFactory factory) : IDonorRepository
{
    /// <summary>
    /// SQL form of EligibilityRules (age 18-65, weight >= 50 kg, no active deferral, 90 days since last donation).
    /// Requires an @Today parameter.
    /// </summary>
    public const string EligiblePredicate =
        "IsActive = 1 AND WeightKg >= 50 AND (DeferralUntil IS NULL OR DeferralUntil <= @Today) " +
        "AND DateOfBirth <= DATEADD(YEAR, -18, @Today) AND DateOfBirth > DATEADD(YEAR, -66, @Today) " +
        "AND (LastDonationDate IS NULL OR LastDonationDate <= DATEADD(DAY, -90, @Today))";

    private const string SelectDonor =
        "SELECT d.*, g.Name AS BloodGroup FROM dbo.Donors d JOIN dbo.BloodGroups g ON g.BloodGroupId = d.BloodGroupId";

    public async Task<IReadOnlyList<Donor>> SearchAsync(DonorSearchCriteria c, DateTime today)
    {
        var sql = new StringBuilder("SELECT TOP (200) d.*, g.Name AS BloodGroup FROM dbo.Donors d " +
                                    "JOIN dbo.BloodGroups g ON g.BloodGroupId = d.BloodGroupId WHERE 1 = 1");
        var p = new DynamicParameters();
        p.Add("Today", today.Date, DbType.Date);

        if (!string.IsNullOrWhiteSpace(c.Term))
        {
            sql.Append(" AND (d.FullName LIKE @Like OR d.Phone LIKE @Like)");
            p.Add("Like", $"%{c.Term.Trim()}%");
        }
        if (c.BloodGroupId.HasValue)
        {
            sql.Append(" AND d.BloodGroupId = @GroupId");
            p.Add("GroupId", c.BloodGroupId.Value);
        }
        if (c.EligibleOnly)
            sql.Append(" AND ").Append(EligiblePredicate);

        sql.Append(" ORDER BY d.FullName");

        await using var conn = factory.Create();
        return (await conn.QueryAsync<Donor>(sql.ToString(), p)).AsList();
    }

    public async Task<Donor?> GetAsync(int donorId)
    {
        await using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<Donor>(
            SelectDonor + " WHERE d.DonorId = @donorId", new { donorId });
    }

    public async Task<int> CreateAsync(Donor donor)
    {
        const string sql = @"
INSERT INTO dbo.Donors (FullName, DateOfBirth, Gender, BloodGroupId, Phone, Email, Address, WeightKg, DeferralUntil, DeferralReason, IsActive)
OUTPUT INSERTED.DonorId
VALUES (@FullName, @DateOfBirth, @Gender, @BloodGroupId, @Phone, @Email, @Address, @WeightKg, @DeferralUntil, @DeferralReason, @IsActive);";

        await using var conn = factory.Create();
        try
        {
            return await conn.ExecuteScalarAsync<int>(sql, donor);
        }
        catch (SqlException ex) when (SqlErrorTranslator.IsBusinessError(ex))
        {
            throw SqlErrorTranslator.ToBusinessException(ex);
        }
    }

    public async Task<bool> UpdateAsync(Donor donor)
    {
        const string sql = @"
UPDATE dbo.Donors
SET FullName = @FullName, DateOfBirth = @DateOfBirth, Gender = @Gender, BloodGroupId = @BloodGroupId,
    Phone = @Phone, Email = @Email, Address = @Address, WeightKg = @WeightKg,
    DeferralUntil = @DeferralUntil, DeferralReason = @DeferralReason, IsActive = @IsActive
WHERE DonorId = @DonorId;";

        await using var conn = factory.Create();
        try
        {
            return await conn.ExecuteAsync(sql, donor) > 0;
        }
        catch (SqlException ex) when (SqlErrorTranslator.IsBusinessError(ex))
        {
            throw SqlErrorTranslator.ToBusinessException(ex);
        }
    }

    public async Task<IReadOnlyList<DonationHistoryItem>> GetDonationHistoryAsync(int donorId)
    {
        const string sql = @"
SELECT d.DonationId, d.DonationDate, c.Name AS Component, d.VolumeMl, d.Notes,
       u.UnitNumber, u.ExpiryDate AS UnitExpiryDate, u.Status AS UnitStatus
FROM dbo.Donations d
JOIN dbo.BloodComponents c ON c.ComponentId = d.ComponentId
JOIN dbo.BloodUnits u ON u.DonationId = d.DonationId
WHERE d.DonorId = @donorId
ORDER BY d.DonationDate DESC, d.DonationId DESC;";

        await using var conn = factory.Create();
        return (await conn.QueryAsync<DonationHistoryItem>(sql, new { donorId })).AsList();
    }
}
