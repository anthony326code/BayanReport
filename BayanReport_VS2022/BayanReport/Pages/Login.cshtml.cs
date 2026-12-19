using BayanReport.Data;
using BayanReport.Models;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

public class LoginModel : PageModel
{
    private readonly Db _db;

    [BindProperty] public string Identifier { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    public string Error { get; set; }

    public LoginModel(Db db) { _db = db; }

    public IActionResult OnGet()
    {
        if (User.Identity.IsAuthenticated) return RedirectToPage("/Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var id = (Identifier ?? "").Trim().ToLower();

        await using var conn = await _db.OpenAsync();
        var user = await conn.QueryFirstOrDefaultAsync<UserRow>(
            "SELECT * FROM users WHERE email = @id OR username = @id LIMIT 1", new { id });

        if (user != null && !string.IsNullOrEmpty(Password) &&
            BCrypt.Net.BCrypt.Verify(Password, user.PasswordHash))
        {
            await Helpers.SignInUserAsync(HttpContext, user);
            return user.Role == "official" ? RedirectToPage("/Dashboard") : RedirectToPage("/Report");
        }

        Error = "Wrong username or password";
        return Page();
    }
}
