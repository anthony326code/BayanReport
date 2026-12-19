using System.Security.Claims;
using BayanReport.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BayanReport;

public static class Helpers
{
    public const int MinPasswordLength = 6;

    public static string BadgeClass(string status) =>
        "badge badge-" + status.ToLower().Replace(' ', '-');

    public static string FormatDate(DateTime d) => d.ToString("MMM d, yyyy h:mm tt");

    public static string Truncate(string s, int max) =>
        string.IsNullOrEmpty(s) || s.Length <= max ? s : s.Substring(0, max) + "...";

    public static int UserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier));

    public static int BarangayId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue("barangay_id"));

    public static async Task SignInUserAsync(HttpContext http, UserRow u)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, u.UserId.ToString()),
            new Claim(ClaimTypes.Name, u.FullName),
            new Claim(ClaimTypes.Role, u.Role),
            new Claim("barangay_id", u.BarangayId.HasValue ? u.BarangayId.Value.ToString() : "0")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}

public static class PhotoStore
{
    private const long MaxBytes = 8 * 1024 * 1024;

    public static async Task<(string Name, string Error)> SaveAsync(IFormFile file, IWebHostEnvironment env)
    {
        if (file == null || file.Length == 0)
            return (null, "Please attach a photo of the problem.");
        if (file.Length > MaxBytes)
            return (null, "The photo is too large (maximum 8 MB).");

        var head = new byte[12];
        int read;
        using (var s = file.OpenReadStream())
        {
            read = await s.ReadAsync(head, 0, 12);
        }
        var ext = read == 12 ? DetectExtension(head) : null;
        if (ext == null)
            return (null, "Only image files (JPG, PNG, GIF or WEBP) are accepted.");

        var dir = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + ext;
        using (var fs = File.Create(Path.Combine(dir, name)))
        {
            await file.CopyToAsync(fs);
        }
        return (name, null);
    }

    public static void Delete(string name, IWebHostEnvironment env)
    {
        if (string.IsNullOrEmpty(name)) return;
        var path = Path.Combine(env.WebRootPath, "uploads", Path.GetFileName(name));
        if (File.Exists(path)) File.Delete(path);
    }

    // Checks the real file signature, not just the file name
    private static string DetectExtension(byte[] h)
    {
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return ".png";
        if (h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38) return ".gif";
        if (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
            h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50) return ".webp";
        return null;
    }
}
