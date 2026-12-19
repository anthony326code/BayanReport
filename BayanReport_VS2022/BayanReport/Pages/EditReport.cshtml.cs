using BayanReport.Data;
using BayanReport.Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

// UPDATE: a resident corrects their own report while it is still Pending.
[Authorize(Roles = "resident")]
public class EditReportModel : PageModel
{
    private readonly Db _db;

    [BindProperty] public int TypeId { get; set; }
    [BindProperty] public int IssueId { get; set; }
    [BindProperty] public int BarangayId { get; set; }
    [BindProperty] public string Location { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";

    public string ReferenceNo { get; set; }
    public List<ProblemType> Types { get; set; } = new();
    public List<Issue> Issues { get; set; } = new();
    public List<Barangay> Barangays { get; set; } = new();
    public List<string> Errors { get; } = new();

    public EditReportModel(Db db) { _db = db; }

    private async Task<ReportRow> LoadReportAsync(int id)
    {
        await using var c = await _db.OpenAsync();
        return await c.QueryFirstOrDefaultAsync<ReportRow>(
            @"SELECT r.report_id, r.reference_no, r.status, r.barangay_id, r.issue_id,
                     r.location, r.description, i.type_id
                FROM reports r JOIN issues i ON i.issue_id = r.issue_id
               WHERE r.report_id = @id AND r.user_id = @uid",
            new { id, uid = User.UserId() });
    }

    private async Task LoadListsAsync()
    {
        Types = await _db.GetTypesAsync();
        Issues = await _db.GetIssuesAsync();
        Barangays = await _db.GetBarangaysAsync();
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var report = await LoadReportAsync(id);
        if (report == null) { TempData["Error"] = "Report not found."; return RedirectToPage("/MyReports"); }
        if (report.Status != "Pending")
        {
            TempData["Error"] = "Only Pending reports can be edited. The barangay has already started work on this one.";
            return RedirectToPage("/MyReports");
        }

        ReferenceNo = report.ReferenceNo;
        TypeId = report.TypeId;
        IssueId = report.IssueId;
        BarangayId = report.BarangayId;
        Location = report.Location;
        Description = report.Description;
        await LoadListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var report = await LoadReportAsync(id);
        if (report == null) { TempData["Error"] = "Report not found."; return RedirectToPage("/MyReports"); }
        if (report.Status != "Pending")
        {
            TempData["Error"] = "Only Pending reports can be edited.";
            return RedirectToPage("/MyReports");
        }

        ReferenceNo = report.ReferenceNo;
        await LoadListsAsync();
        Location = (Location ?? "").Trim();
        Description = (Description ?? "").Trim();

        var missing = new List<string>();
        if (TypeId == 0) missing.Add("Problem type");
        if (IssueId == 0) missing.Add("Specific problem");
        if (BarangayId == 0) missing.Add("Barangay");
        if (Location == "") missing.Add("Street or landmark");
        if (Description == "") missing.Add("Description");
        if (missing.Count > 0) Errors.Add("Please fill in: " + string.Join(", ", missing) + ".");
        if (Location.Length > 200) Errors.Add("Location is too long (200 characters max).");
        if (Description.Length > 1000) Errors.Add("Description is too long (1000 characters max).");
        if (Errors.Count == 0 &&
            (!Issues.Any(i => i.IssueId == IssueId) || !Barangays.Any(b => b.BarangayId == BarangayId)))
            Errors.Add("Invalid problem or barangay selected.");

        if (Errors.Count > 0) return Page();

        await using var c = await _db.OpenAsync();
        await c.ExecuteAsync(
            @"UPDATE reports
                 SET issue_id = @IssueId, barangay_id = @BarangayId,
                     location = @Location, description = @Description
               WHERE report_id = @id AND user_id = @uid AND status = 'Pending'",
            new { IssueId, BarangayId, Location, Description, id, uid = User.UserId() });

        TempData["Success"] = $"Report {report.ReferenceNo} was updated.";
        return RedirectToPage("/MyReports");
    }
}
