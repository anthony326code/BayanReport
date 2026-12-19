using Dapper;

namespace BayanReport.Data;

public static class Seeder
{
    public const string DefaultOfficialPassword = "Bayan@2026";

    // Creates 14 official accounts the first time the app runs.
    // Username = barangay name in lowercase without spaces (e.g. "yati", "sanroque").
    public static async Task SeedOfficialsAsync(Db db)
    {
        await using var conn = await db.OpenAsync();
        var count = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM users WHERE role = 'official'");
        if (count > 0) return;

        var barangays = await db.GetBarangaysAsync();
        foreach (var b in barangays)
        {
            await conn.ExecuteAsync(
                @"INSERT INTO users (role, full_name, username, password_hash, barangay_id)
                  VALUES ('official', @FullName, @Username, @Hash, @BarangayId)",
                new
                {
                    FullName = "Barangay " + b.Name,
                    Username = b.Name.ToLower().Replace(" ", ""),
                    Hash = BCrypt.Net.BCrypt.HashPassword(DefaultOfficialPassword),
                    BarangayId = b.BarangayId
                });
        }
        Console.WriteLine($"Created {barangays.Count} barangay official accounts. Starting password: {DefaultOfficialPassword}");
    }
}
