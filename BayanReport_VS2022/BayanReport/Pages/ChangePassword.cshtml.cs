using BayanReport.Data;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

// UPDATE: a logged-in user (resident or official) changes their own password.
[Authorize]
public class ChangePasswordModel : PageModel
{
    private readonly Db _db;

    [BindProperty] public string Current { get; set; } = "";
    [BindProperty] public string NewPassword { get; set; } = "";
    [BindProperty] public string Confirm { get; set; } = "";
    public List<string> Errors { get; } = new();

    public ChangePasswordModel(Db db) { _db = db; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        Current ??= "";
        NewPassword ??= "";
        Confirm ??= "";

        await using var conn = await _db.OpenAsync();
        var hash = await conn.ExecuteScalarAsync<string>(
            "SELECT password_hash FROM users WHERE user_id = @uid", new { uid = User.UserId() });

        if (string.IsNullOrEmpty(hash) || !BCrypt.Net.BCrypt.Verify(Current, hash))
            Errors.Add("The current password is wrong.");
        if (NewPassword.Length < Helpers.MinPasswordLength)
            Errors.Add($"The new password must be at least {Helpers.MinPasswordLength} characters.");
        if (NewPassword != "" && NewPassword == Current)
            Errors.Add("The new password must be different from the current one.");
        if (NewPassword != Confirm)
            Errors.Add("The new password and its confirmation do not match.");

        if (Errors.Count > 0) return Page();

        await conn.ExecuteAsync(
            "UPDATE users SET password_hash = @hash WHERE user_id = @uid",
            new { hash = BCrypt.Net.BCrypt.HashPassword(NewPassword), uid = User.UserId() });

        TempData["Success"] = "Password changed";
        return User.IsInRole("official") ? RedirectToPage("/Dashboard") : RedirectToPage("/MyReports");
    }
}
