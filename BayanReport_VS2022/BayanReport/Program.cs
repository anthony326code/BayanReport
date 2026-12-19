using BayanReport.Data;
using Microsoft.AspNetCore.Authentication.Cookies;

// Lets Dapper map SQL columns like report_id to C# properties like ReportId
Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddSingleton<Db>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// First run: create one official account per barangay (the "System Owner" step)
try
{
    await Seeder.SeedOfficialsAsync(app.Services.GetRequiredService<Db>());
}
catch (Exception ex)
{
    Console.WriteLine("DATABASE ERROR: " + ex.Message);
    Console.WriteLine("Check the connection string in appsettings.json and that database.sql was run in MySQL Workbench.");
    throw;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Index");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();
