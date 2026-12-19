using BayanReport.Data;
using BayanReport.Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

// Barangay Official: DISPLAY own barangay's reports (filters + totals)
// and the TRANSACTION that saves a status update.
[Authorize(Roles = "official")]
public class DashboardModel : PageModel
{
    private readonly Db _db;

    [BindProperty(SupportsGet = true, Name = "type")]
    public int TypeFilter { get; set; }

    [BindProperty(SupportsGet = true, Name = "status")]
    public string StatusFilter { get; set; } = "";

    public string BarangayName { get; set; } = "";
    public Dictionary<string, int> Totals { get; set; } =
        new() { ["Pending"] = 0, ["In Progress"] = 0, ["Fixed"] = 0 };
    public List<ProblemType> Types { get; set; } = new();
    public List<ReportRow> Reports { get; set; } = new();

    public DashboardModel(Db db) { _db = db; }

    public async Task OnGetAsync()
    {
        var bid = User.BarangayId();
        if (!Statuses.All.Contains(StatusFilter ?? "")) StatusFilter = "";

        Types = await _db.GetTypesAsync();
        await using var c = await _db.OpenAsync();

        BarangayName = await c.ExecuteScalarAsync<string>(
            "SELECT name FROM barangays WHERE barangay_id = @bid", new { bid }) ?? "";

        var counts = await c.QueryAsync<StatusCount>(
            "SELECT status, COUNT(*) AS count FROM reports WHERE barangay_id = @bid GROUP BY status",
            new { bid });
        foreach (var row in counts) Totals[row.Status] = (int)row.Count;

        Reports = (await c.QueryAsync<ReportRow>(
            @"SELECT r.report_id, r.reference_no, r.location, r.description, r.photo, r.status, r.created_at,
                     i.name AS issue, t.name AS type,
                     (SELECT ru.remark FROM report_updates ru WHERE ru.report_id = r.report_id
                       ORDER BY ru.update_id DESC LIMIT 1) AS last_remark
                FROM reports r
                JOIN issues i        ON i.issue_id = r.issue_id
                JOIN problem_types t ON t.type_id  = i.type_id
               WHERE r.barangay_id = @bid
                 AND (@t = 0  OR t.type_id = @t)
                 AND (@s = '' OR r.status  = @s)
               ORDER BY r.created_at DESC, r.report_id DESC",
            new { bid, t = TypeFilter, s = StatusFilter })).ToList();
    }

    // TRANSACTION (Resident <-> Barangay Official):
    // saving a status update changes TWO tables together, or neither:
    //   (a) reports.status          UPDATE
    //   (b) report_updates history  INSERT
    public async Task<IActionResult> OnPostUpdateStatusAsync(int reportId, string newStatus, string remark, int fType, string fStatus)
    {
        var back = RedirectToPage(new
        {
            type = fType > 0 ? fType : (int?)null,
            status = string.IsNullOrEmpty(fStatus) ? null : fStatus
        });

        remark = (remark ?? "").Trim();
        if (!Statuses.All.Contains(newStatus ?? ""))
        {
            TempData["Error"] = "Invalid status.";
            return back;
        }
        if (remark.Length > 255)
        {
            TempData["Error"] = "The remark is too long (255 characters max).";
            return back;
        }

        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            // Lock the row. An official may only touch reports of their own barangay.
            var report = await conn.QueryFirstOrDefaultAsync<StatusInfo>(
                "SELECT status, reference_no FROM reports WHERE report_id = @reportId AND barangay_id = @bid FOR UPDATE",
                new { reportId, bid = User.BarangayId() }, tx);

            if (report == null)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Report not found in your barangay.";
                return back;
            }
            if (report.Status == newStatus && remark == "")
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Nothing to update. Pick a new status or type a remark.";
                return back;
            }

            await conn.ExecuteAsync(
                "UPDATE reports SET status = @newStatus WHERE report_id = @reportId",
                new { newStatus, reportId }, tx);

            await conn.ExecuteAsync(
                @"INSERT INTO report_updates (report_id, official_id, status, remark)
                  VALUES (@reportId, @oid, @newStatus, @remark)",
                new { reportId, oid = User.UserId(), newStatus, remark = remark == "" ? null : remark }, tx);

            await tx.CommitAsync();
            TempData["Success"] = $"Report {report.ReferenceNo} updated to {newStatus}. The resident can see it on the Track page.";
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "The update could not be saved, so nothing was changed. Please try again.";
        }
        return back;
    }
}
