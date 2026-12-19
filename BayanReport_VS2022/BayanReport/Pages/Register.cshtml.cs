using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using BayanReport.Data;
using BayanReport.Models;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BayanReport.Pages;

public class RegisterModel : PageModel
{
    private readonly Db _db;

    [BindProperty] public string FullName { get; set; } = "";
    [BindProperty] public string Email { get; set; } = "";
    [BindProperty] public string Mobile { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public string Confirm { get; set; } = "";
    public List<string> Errors { get; } = new();

    public RegisterModel(Db db) { _db = db; }

    public IActionResult OnGet()
    {
        if (User.Identity.IsAuthenticated) return RedirectToPage("/Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        FullName = (FullName ?? "").Trim();
        Email = (Email ?? "").Trim().ToLower();
        Mobile = (Mobile ?? "").Trim();
        Password ??= "";
        Confirm ??= "";

        if (FullName == "" || Email == "" || Password == "")
            Errors.Add("Full name, email and password are required.");
        if (FullName.Length > 100)
            Errors.Add("Full name is too long.");
        if (Email != "" && !new EmailAddressAttribute().IsValid(Email))
            Errors.Add("Please enter a valid email address.");
        if (Mobile != "" && !Regex.IsMatch(Mobile, @"^[0-9+\- ]{7,20}$"))
            Errors.Add("Mobile number may only contain digits, spaces, + and -.");
        if (Password != "" && Password.Length < Helpers.MinPasswordLength)
            Errors.Add($"Password must be at least {Helpers.MinPasswordLength} characters.");
        if (Password != Confirm)
            Errors.Add("The two passwords do not match.");

        await using var conn = await _db.OpenAsync();

        if (Errors.Count == 0)
        {
            var exists = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM users WHERE email = @Email", new { Email });
            if (exists > 0)
                Errors.Add("That email is already registered. Try logging in.");
        }

        if (Errors.Count > 0) return Page();

        var newId = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO users (role, full_name, email, mobile, password_hash)
              VALUES ('resident', @FullName, @Email, @Mobile, @Hash);
              SELECT LAST_INSERT_ID();",
            new
            {
                FullName,
                Email,
                Mobile = Mobile == "" ? null : Mobile,
                Hash = BCrypt.Net.BCrypt.HashPassword(Password)
            });

        var user = await conn.QuerySingleAsync<UserRow>("SELECT * FROM users WHERE user_id = @newId", new { newId });
        await Helpers.SignInUserAsync(HttpContext, user);
        TempData["Success"] = "Welcome to BayanReport! Your account is ready.";
        return RedirectToPage("/Report");
    }
}
