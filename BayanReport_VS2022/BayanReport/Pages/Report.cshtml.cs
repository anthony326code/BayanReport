using BayanReport.Data;
using BayanReport.Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

// DATA ENTRY: a resident files a street-problem report with a photo.
[Authorize(Roles = "resident")]
public class ReportModel : PageModel
{
    private readonly Db _db;
    private readonly IWebHostEnvironment _env;

    [BindProperty] public int TypeId { get; set; }
    [BindProperty] public int IssueId { get; set; }
    [BindProperty] public int BarangayId { get; set; }
    [BindProperty] public string Location { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public IFormFile Photo { get; set; }

    public List<ProblemType> Types { get; set; } = new();
    public List<Issue> Issues { get; set; } = new();
    public List<Barangay> Barangays { get; set; } = new();
    public List<string> Errors { get; } = new();
    public string DoneRef { get; set; }

    public ReportModel(Db db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private async Task LoadListsAsync()
    {
        Types = await _db.GetTypesAsync();
        Issues = await _db.GetIssuesAsync();
        Barangays = await _db.GetBarangaysAsync();
    }

    public async Task OnGetAsync(int? done)
    {
        await LoadListsAsync();
        if (done.HasValue)
        {
            await using var c = await _db.OpenAsync();
            DoneRef = await c.ExecuteScalarAsync<string>(
                "SELECT reference_no FROM reports WHERE report_id = @done AND user_id = @uid",
                new { done = done.Value, uid = User.UserId() });
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadListsAsync();
        Location = (Location ?? "").Trim();
        Description = (Description ?? "").Trim();

        // Required-field check: list everything that is missing
        var missing = new List<string>();
        if (TypeId == 0) missing.Add("Problem type");
        if (IssueId == 0) missing.Add("Specific problem");
        if (BarangayId == 0) missing.Add("Barangay");
        if (Location == "") missing.Add("Street or landmark");
        if (Description == "") missing.Add("Description");
        if (Photo == null || Photo.Length == 0) missing.Add("Photo");
        if (missing.Count > 0)
            Errors.Add("Please fill in: " + string.Join(", ", missing) + ".");
        if (Location.Length > 200) Errors.Add("Location is too long (200 characters max).");
        if (Description.Length > 1000) Errors.Add("Description is too long (1000 characters max).");

        if (Errors.Count == 0)
        {
            if (!Issues.Any(i => i.IssueId == IssueId) || !Barangays.Any(b => b.BarangayId == BarangayId))
                Errors.Add("Invalid problem or barangay selected.");
        }

        string photoName = null;
        if (Errors.Count == 0)
        {
            var (name, error) = await PhotoStore.SaveAsync(Photo, _env);
            if (name == null) Errors.Add(error);
            photoName = name;
        }

        if (Errors.Count > 0) return Page();

        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            // TRANSACTION: insert the report, then build its reference number from the new id
            var newId = await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO reports (user_id, barangay_id, issue_id, location, description, photo)
                  VALUES (@uid, @BarangayId, @IssueId, @Location, @Description, @photoName);
                  SELECT LAST_INSERT_ID();",
                new { uid = User.UserId(), BarangayId, IssueId, Location, Description, photoName }, tx);

            var refNo = "BR-" + newId.ToString("D4");
            await conn.ExecuteAsync(
                "UPDATE reports SET reference_no = @refNo WHERE report_id = @newId",
                new { refNo, newId }, tx);

            await tx.CommitAsync();
            return RedirectToPage(new { done = newId });
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            PhotoStore.Delete(photoName, _env);
            Errors.Add("Sorry, your report could not be saved. Please try again.");
            return Page();
        }
    }
}
