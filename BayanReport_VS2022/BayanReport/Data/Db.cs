using BayanReport.Models;
using Dapper;
using MySqlConnector;

namespace BayanReport.Data;

public class Db
{
    private readonly string _connectionString;

    public Db(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("Default");
    }

    public async Task<MySqlConnection> OpenAsync()
    {
        var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();
        return conn;
    }

    public async Task<List<Barangay>> GetBarangaysAsync()
    {
        await using var c = await OpenAsync();
        return (await c.QueryAsync<Barangay>("SELECT barangay_id, name FROM barangays ORDER BY name")).ToList();
    }

    public async Task<List<ProblemType>> GetTypesAsync()
    {
        await using var c = await OpenAsync();
        return (await c.QueryAsync<ProblemType>("SELECT type_id, name FROM problem_types ORDER BY type_id")).ToList();
    }

    public async Task<List<Issue>> GetIssuesAsync()
    {
        await using var c = await OpenAsync();
        return (await c.QueryAsync<Issue>("SELECT issue_id, type_id, name FROM issues ORDER BY issue_id")).ToList();
    }
}
