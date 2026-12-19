using BayanReport.Data;
using Dapper;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

public class IndexModel : PageModel
{
    private readonly Db _db;
    public int Total { get; set; }
    public int FixedCount { get; set; }

    public IndexModel(Db db) { _db = db; }

    public async Task OnGetAsync()
    {
        await using var c = await _db.OpenAsync();
        Total = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM reports");
        FixedCount = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM reports WHERE status = 'Fixed'");
    }
}
