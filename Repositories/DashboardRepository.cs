using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using Dapper;

namespace BloodBankManagement.Repositories;

public interface IDashboardRepository
{
    Task<DashboardCounts> GetCountsAsync(DateTime today, int expiringSoonDays);
    Task<IReadOnlyList<RecentDonation>> GetRecentDonationsAsync(int count);
}

public class DashboardRepository(ISqlConnectionFactory factory) : IDashboardRepository
{
    public async Task<DashboardCounts> GetCountsAsync(DateTime today, int expiringSoonDays)
    {
        var sql = $@"
SELECT
  (SELECT COUNT(*) FROM dbo.Donors WHERE IsActive = 1) AS ActiveDonors,
  (SELECT COUNT(*) FROM dbo.Donors WHERE {DonorRepository.EligiblePredicate}) AS EligibleDonors,
  (SELECT COUNT(*) FROM dbo.Recipients WHERE IsActive = 1) AS ActiveRecipients,
  (SELECT COUNT(*) FROM dbo.BloodRequests WHERE Status IN ('Pending','PartiallyIssued')) AS OpenRequests,
  (SELECT COUNT(*) FROM dbo.BloodUnits WHERE Status = 'Available' AND ExpiryDate >= @Today) AS UnitsAvailable,
  (SELECT COUNT(*) FROM dbo.BloodUnits WHERE Status = 'Available' AND ExpiryDate >= @Today
                                         AND ExpiryDate <= DATEADD(DAY, @Soon, @Today)) AS UnitsExpiringSoon,
  (SELECT COUNT(*) FROM dbo.BloodUnits WHERE Status = 'Expired'
                                         OR (Status = 'Available' AND ExpiryDate < @Today)) AS UnitsExpired;";

        await using var conn = factory.Create();
        return await conn.QuerySingleAsync<DashboardCounts>(sql, new { Today = today.Date, Soon = expiringSoonDays });
    }

    public async Task<IReadOnlyList<RecentDonation>> GetRecentDonationsAsync(int count)
    {
        const string sql = @"
SELECT TOP (@count) d.DonationDate, dn.FullName AS DonorName, g.Name AS BloodGroup, c.Name AS Component, u.UnitNumber
FROM dbo.Donations d
JOIN dbo.Donors dn ON dn.DonorId = d.DonorId
JOIN dbo.BloodGroups g ON g.BloodGroupId = dn.BloodGroupId
JOIN dbo.BloodComponents c ON c.ComponentId = d.ComponentId
JOIN dbo.BloodUnits u ON u.DonationId = d.DonationId
ORDER BY d.DonationDate DESC, d.DonationId DESC;";

        await using var conn = factory.Create();
        return (await conn.QueryAsync<RecentDonation>(sql, new { count })).AsList();
    }
}
