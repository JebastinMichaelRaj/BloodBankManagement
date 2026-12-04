using Microsoft.Data.SqlClient;

namespace BloodBankManagement.Infrastructure;

/// <summary>
/// Stored procedures raise business errors with THROW 50000-50999.
/// Unique-key violations (2601/2627) are also treated as user-facing errors.
/// </summary>
public static class SqlErrorTranslator
{
    public static bool IsBusinessError(SqlException ex) =>
        (ex.Number >= 50000 && ex.Number < 51000) || ex.Number is 2601 or 2627;

    public static BusinessRuleException ToBusinessException(SqlException ex) =>
        ex.Number >= 50000 && ex.Number < 51000
            ? new BusinessRuleException(ex.Message, ex)
            : new BusinessRuleException("A record with the same unique value (for example, phone number) already exists.", ex);
}
