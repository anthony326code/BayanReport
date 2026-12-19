namespace BayanReport.Models;

public static class Statuses
{
    public static readonly string[] All = { "Pending", "In Progress", "Fixed" };
}

public class UserRow
{
    public int UserId { get; set; }
    public string Role { get; set; }
    public string FullName { get; set; }
    public string Email { get; set; }
    public string Username { get; set; }
    public string Mobile { get; set; }
    public string PasswordHash { get; set; }
    public int? BarangayId { get; set; }
}

public class Barangay
{
    public int BarangayId { get; set; }
    public string Name { get; set; }
}

public class ProblemType
{
    public int TypeId { get; set; }
    public string Name { get; set; }
}

public class Issue
{
    public int IssueId { get; set; }
    public int TypeId { get; set; }
    public string Name { get; set; }
}

public class ReportRow
{
    public int ReportId { get; set; }
    public string ReferenceNo { get; set; }
    public int UserId { get; set; }
    public int BarangayId { get; set; }
    public int IssueId { get; set; }
    public int TypeId { get; set; }
    public string Location { get; set; }
    public string Description { get; set; }
    public string Photo { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Issue { get; set; }
    public string Type { get; set; }
    public string Barangay { get; set; }
    public string LastRemark { get; set; }
}

public class UpdateRow
{
    public string Status { get; set; }
    public string Remark { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Official { get; set; }
}

public class StatusInfo
{
    public string Status { get; set; }
    public string ReferenceNo { get; set; }
}

public class StatusCount
{
    public string Status { get; set; }
    public long Count { get; set; }
}
