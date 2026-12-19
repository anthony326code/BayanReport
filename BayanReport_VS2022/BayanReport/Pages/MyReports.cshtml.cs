using BayanReport.Data;
using BayanReport.Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

// DISPLAY (resident's own reports) + DELETE (only while Pending)
[Authorize(Roles = "resident")]
public class MyReportsModel : PageModel
{
    private readonly Db _db;
    private readonly IWebHostEnvironment _env;

    public List<ReportRow> Reports { get; set; } = new();

    public MyReportsModel(Db db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task OnGetAsync()
    {
        await using var c = await _db.OpenAsync();
        Reports = (await c.QueryAsync<ReportRow>(
            @"SELECT r.report_id, r.reference_no, r.location, r.status, r.photo, r.created_at,
                     i.name AS issue, t.name AS type, b.name AS barangay
                FROM reports r
                JOIN issues i        ON i.issue_id = r.issue_id
                JOIN problem_types t ON t.type_id  = i.type_id
                JOIN barangays b     ON b.barangay_id = r.barangay_id
               WHERE r.user_id = @uid
               ORDER BY r.created_at DESC, r.report_id DESC",
            new { uid = User.UserId() })).ToList();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int reportId)
    {
        await using var c = await _db.OpenAsync();
        var report = await c.QueryFirstOrDefaultAsync<ReportRow>(
            "SELECT report_id, reference_no, photo, status FROM reports WHERE report_id = @reportId AND user_id = @uid",
            new { reportId, uid = User.UserId() });

        if (report == null)
        {
            TempData["Error"] = "Report not found.";
        }
        else if (report.Status != "Pending")
        {
            TempData["Error"] = "Only Pending reports can be deleted. The barangay has already started work on this one.";
        }
        else
        {
            // report_updates rows are removed automatically (ON DELETE CASCADE)
            var rows = await c.ExecuteAsync(
                "DELETE FROM reports WHERE report_id = @reportId AND user_id = @uid AND status = 'Pending'",
                new { reportId, uid = User.UserId() });
            if (rows == 1)
            {
                PhotoStore.Delete(report.Photo, _env);
                TempData["Success"] = $"Report {report.ReferenceNo} was deleted.";
            }
            else
            {
                TempData["Error"] = "The report could not be deleted because its status just changed.";
            }
        }
        return RedirectToPage();
    }
}
