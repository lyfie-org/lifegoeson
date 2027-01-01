using Dapper;
using Microsoft.Data.Sqlite;

namespace Iamalive.Data;

public sealed class SqliteDatabase(DataDirectory directory)
{
    static SqliteDatabase() => DapperTypes.Register();

    private const string ConnectionRules = "pragma foreign_keys = on; pragma synchronous = full;";

    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = directory.DatabaseFile,
        DefaultTimeout = 30,
    }.ToString();

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        connection.Execute(ConnectionRules);
        return connection;
    }

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(ConnectionRules);
        return connection;
    }

    public async Task<bool> AnswersAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenAsync(cancellationToken);
            return await connection.ExecuteScalarAsync<long>("select count(*) from schema_migration") > 0;
        }
        catch (SqliteException)
        {
            return false;
        }
    }
}
