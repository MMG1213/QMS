namespace Qms.Api.Models;

/// <summary>
/// Per-user profile preferences and private profile-photo metadata.
/// The photo itself is stored outside wwwroot; only its generated filename
/// and content type are persisted in SQL Server.
/// </summary>
public class MyProfile
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string? ProfilePhotoPath { get; set; }

    public string? ProfilePhotoContentType { get; set; }

    public bool InAppNotifications { get; set; } = true;

    public string Theme { get; set; } = "System";

    public AppUser User { get; set; } = null!;
}
