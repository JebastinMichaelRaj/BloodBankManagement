using System.Text;
using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using Dapper;
using Microsoft.Data.SqlClient;

namespace BloodBankManagement.Repositories;

public interface IRecipientRepository
{
    Task<IReadOnlyList<Recipient>> SearchAsync(RecipientSearchCriteria criteria);
    Task<Recipient?> GetAsync(int recipientId);
    Task<int> CreateAsync(Recipient recipient);
    Task<bool> UpdateAsync(Recipient recipient);
}

public class RecipientRepository(ISqlConnectionFactory factory) : IRecipientRepository
{
    public async Task<IReadOnlyList<Recipient>> SearchAsync(RecipientSearchCriteria c)
    {
        var sql = new StringBuilder("SELECT TOP (200) r.*, g.Name AS BloodGroup FROM dbo.Recipients r " +
                                    "JOIN dbo.BloodGroups g ON g.BloodGroupId = r.BloodGroupId WHERE 1 = 1");
        var p = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(c.Term))
        {
            sql.Append(" AND (r.FullName LIKE @Like OR r.Phone LIKE @Like OR r.Hospital LIKE @Like)");
            p.Add("Like", $"%{c.Term.Trim()}%");
        }
        if (c.BloodGroupId.HasValue)
        {
            sql.Append(" AND r.BloodGroupId = @GroupId");
            p.Add("GroupId", c.BloodGroupId.Value);
        }
        sql.Append(" ORDER BY r.FullName");

        await using var conn = factory.Create();
        return (await conn.QueryAsync<Recipient>(sql.ToString(), p)).AsList();
    }

    public async Task<Recipient?> GetAsync(int recipientId)
    {
        await using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<Recipient>(
            "SELECT r.*, g.Name AS BloodGroup FROM dbo.Recipients r " +
            "JOIN dbo.BloodGroups g ON g.BloodGroupId = r.BloodGroupId WHERE r.RecipientId = @recipientId",
            new { recipientId });
    }

    public async Task<int> CreateAsync(Recipient r)
    {
        const string sql = @"
INSERT INTO dbo.Recipients (FullName, DateOfBirth, Gender, BloodGroupId, Phone, Hospital, Address, IsActive)
OUTPUT INSERTED.RecipientId
VALUES (@FullName, @DateOfBirth, @Gender, @BloodGroupId, @Phone, @Hospital, @Address, @IsActive);";

        await using var conn = factory.Create();
        try { return await conn.ExecuteScalarAsync<int>(sql, r); }
        catch (SqlException ex) when (SqlErrorTranslator.IsBusinessError(ex)) { throw SqlErrorTranslator.ToBusinessException(ex); }
    }

    public async Task<bool> UpdateAsync(Recipient r)
    {
        const string sql = @"
UPDATE dbo.Recipients
SET FullName = @FullName, DateOfBirth = @DateOfBirth, Gender = @Gender, BloodGroupId = @BloodGroupId,
    Phone = @Phone, Hospital = @Hospital, Address = @Address, IsActive = @IsActive
WHERE RecipientId = @RecipientId;";

        await using var conn = factory.Create();
        try { return await conn.ExecuteAsync(sql, r) > 0; }
        catch (SqlException ex) when (SqlErrorTranslator.IsBusinessError(ex)) { throw SqlErrorTranslator.ToBusinessException(ex); }
    }
}
