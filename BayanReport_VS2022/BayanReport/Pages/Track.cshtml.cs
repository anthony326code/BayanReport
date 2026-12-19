using BayanReport.Data;
using BayanReport.Models;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

// DISPLAY: anyone can look up a report by its reference number.
public class TrackModel : PageModel
{
    private readonly Db _db;

    [BindProperty(SupportsGet = true, Name = "ref")]
    public string RefNo { get; set; } = "";

    public bool Searched { get; set; }
    public ReportRow Report { get; set; }
    public List<UpdateRow> Updates { get; set; } = new();

    public TrackModel(Db db) { _db = db; }

    public async Task OnGetAsync()
    {
        RefNo = (RefNo ?? "").Trim().ToUpper();
        if (RefNo == "") return;
        Searched = true;

        await using var c = await _db.OpenAsync();
        Report = await c.QueryFirstOrDefaultAsync<ReportRow>(
            @"SELECT r.report_id, r.reference_no, r.location, r.description, r.photo, r.status, r.created_at,
                     i.name AS issue, t.name AS type, b.name AS barangay
                FROM reports r
                JOIN issues i        ON i.issue_id = r.issue_id
                JOIN problem_types t ON t.type_id  = i.type_id
                JOIN barangays b     ON b.barangay_id = r.barangay_id
               WHERE r.reference_no = @RefNo",
            new { RefNo });

        if (Report != null)
        {
            Updates = (await c.QueryAsync<UpdateRow>(
                @"SELECT ru.status, ru.remark, ru.created_at, o.full_name AS official
                    FROM report_updates ru
                    JOIN users o ON o.user_id = ru.official_id
                   WHERE ru.report_id = @id
                   ORDER BY ru.update_id ASC",
                new { id = Report.ReportId })).ToList();
        }
    }
}
