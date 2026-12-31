using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.DTOs;
using Qms.Api.Models;

namespace Qms.Api.Controllers;

[ApiController]
[Route("api/my-profile")]
[Authorize]
public sealed class MyProfileController : ControllerBase
{
    private const long MaxPhotoSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedPhotoTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly QmsDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public MyProfileController(QmsDbContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    [HttpGet]
    public async Task<ActionResult<MyProfileDto>> GetMyProfile(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var user = await _db.AppUsers
            .AsNoTracking()
            .Include(x => x.QMSDepartment)
                .ThenInclude(d => d.DepartmentHeadUser)
            .Include(x => x.MyProfile)
            .SingleOrDefaultAsync(x => x.Id == userId.Value, cancellationToken);

        if (user is null) return NotFound(new { message = "User profile was not found." });

        var profile = user.MyProfile;
        return Ok(new MyProfileDto
        {
            UserId = user.Id,
            EmployeeId = user.EmployeeId,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            DepartmentId = user.DepartmentId,
            DepartmentName = user.QMSDepartment?.DepartmentName,
            DepartmentHeadName = user.QMSDepartment?.DepartmentHeadUser != null && user.QMSDepartment.DepartmentHeadUser.IsActive && user.QMSDepartment.DepartmentHeadUser.Role == QmsRole.DepartmentHead ? user.QMSDepartment.DepartmentHeadUser.FullName : null,
            HasProfilePhoto = !string.IsNullOrWhiteSpace(profile?.ProfilePhotoPath),
            InAppNotifications = profile?.InAppNotifications ?? true,
            Theme = string.IsNullOrWhiteSpace(profile?.Theme) ? "System" : profile.Theme
        });
    }

    [HttpPut("details")]
    public async Task<IActionResult> UpdateDetails(
        [FromBody] UpdateMyProfileDetailsRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var fullName = request.FullName?.Trim();
        var email = request.Email?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 150)
            return BadRequest(new { message = "Full name is required and must be 150 characters or fewer." });

        if (string.IsNullOrWhiteSpace(email) || email.Length > 256 ||
            !System.Text.RegularExpressions.Regex.IsMatch(email,
                @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            return BadRequest(new { message = "Enter a valid email address." });

        var user = await _db.AppUsers.SingleOrDefaultAsync(
            x => x.Id == userId.Value, cancellationToken);
        if (user is null) return NotFound(new { message = "User was not found." });

        var emailInUse = await _db.AppUsers.AnyAsync(
            x => x.Id != userId.Value && x.Email.ToLower() == email, cancellationToken);
        if (emailInUse)
            return Conflict(new { message = "This email address is already used by another QMS account." });

        user.FullName = fullName;
        user.Email = email;
        user.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "The email address could not be saved because it is already assigned to another account." });
        }

        return Ok(new { message = "Profile information updated successfully." });
    }

    [HttpGet("preferences")]
    public async Task<IActionResult> GetPreferences()
    {
        var userId = GetCurrentUserId();

        var profile = await _db.MyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);

        return Ok(new
        {
            inAppNotifications = profile?.InAppNotifications ?? true,
            theme = profile?.Theme ?? "System"
        });
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences(
        [FromBody] UpdateMyProfilePreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var theme = request.Theme?.Trim();
        if (theme is not ("System" or "Light" or "Dark"))
            return BadRequest(new { message = "Theme must be System, Light or Dark." });

        var profile = await _db.MyProfiles
            .SingleOrDefaultAsync(x => x.UserId == userId.Value, cancellationToken);

        if (profile is null)
        {
            var userExists = await _db.AppUsers.AnyAsync(x => x.Id == userId.Value, cancellationToken);
            if (!userExists) return NotFound(new { message = "User was not found." });

            profile = new MyProfile { UserId = userId.Value };
            _db.MyProfiles.Add(profile);
        }

        profile.InAppNotifications = request.InAppNotifications;
        profile.Theme = theme;
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Profile preferences updated successfully." });
    }

    [HttpPost("photo")]
    [RequestSizeLimit(MaxPhotoSizeBytes)]
    public async Task<IActionResult> UploadPhoto(IFormFile? photo, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();
        if (photo is null || photo.Length == 0)
            return BadRequest(new { message = "Select a profile photo to upload." });
        if (photo.Length > MaxPhotoSizeBytes)
            return BadRequest(new { message = "Profile photo must be 5 MB or smaller." });
        if (!AllowedPhotoTypes.Contains(photo.ContentType))
            return BadRequest(new { message = "Only JPEG, PNG and WEBP images are supported." });

        var profile = await _db.MyProfiles
            .SingleOrDefaultAsync(x => x.UserId == userId.Value, cancellationToken);
        if (profile is null)
        {
            profile = new MyProfile { UserId = userId.Value };
            _db.MyProfiles.Add(profile);
        }

        var extension = photo.ContentType.ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => throw new InvalidOperationException("Unsupported image type.")
        };

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(_environment.ContentRootPath, "App_Data", "ProfilePhotos");
        Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, fileName);

        await using (var stream = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await photo.CopyToAsync(stream, cancellationToken);
        }

        var previousFile = profile.ProfilePhotoPath;
        profile.ProfilePhotoPath = fileName;
        profile.ProfilePhotoContentType = photo.ContentType.ToLowerInvariant();
        await _db.SaveChangesAsync(cancellationToken);

        DeleteStoredPhoto(previousFile);
        return Ok(new { message = "Profile photo updated successfully." });
    }

    [HttpGet("photo")]
    public async Task<IActionResult> GetPhoto(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var profile = await _db.MyProfiles.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId.Value, cancellationToken);
        if (profile is null || string.IsNullOrWhiteSpace(profile.ProfilePhotoPath))
            return NotFound();

        var safeFileName = Path.GetFileName(profile.ProfilePhotoPath);
        var path = Path.Combine(_environment.ContentRootPath, "App_Data", "ProfilePhotos", safeFileName);
        if (!System.IO.File.Exists(path)) return NotFound();

        var contentType = AllowedPhotoTypes.Contains(profile.ProfilePhotoContentType ?? string.Empty)
            ? profile.ProfilePhotoContentType!
            : "application/octet-stream";

        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";
        return PhysicalFile(path, contentType);
    }

    [HttpDelete("photo")]
    public async Task<IActionResult> DeletePhoto(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var profile = await _db.MyProfiles
            .SingleOrDefaultAsync(x => x.UserId == userId.Value, cancellationToken);
        if (profile is null || string.IsNullOrWhiteSpace(profile.ProfilePhotoPath))
            return NotFound(new { message = "No profile photo is currently saved." });

        var previousFile = profile.ProfilePhotoPath;
        profile.ProfilePhotoPath = null;
        profile.ProfilePhotoContentType = null;
        await _db.SaveChangesAsync(cancellationToken);
        DeleteStoredPhoto(previousFile);

        return Ok(new { message = "Profile photo removed successfully." });
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var userId) ? userId : null;
    }

    private void DeleteStoredPhoto(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return;
        var safeFileName = Path.GetFileName(fileName);
        var path = Path.Combine(_environment.ContentRootPath, "App_Data", "ProfilePhotos", safeFileName);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
    }
}
