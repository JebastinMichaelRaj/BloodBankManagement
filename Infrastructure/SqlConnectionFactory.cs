using Microsoft.Data.SqlClient;

namespace BloodBankManagement.Infrastructure;

public interface ISqlConnectionFactory
{
    SqlConnection Create();
}

public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("BloodBank")
            ?? throw new InvalidOperationException("Connection string 'BloodBank' is missing from appsettings.json.");
    }

    public SqlConnection Create() => new(_connectionString);
}
