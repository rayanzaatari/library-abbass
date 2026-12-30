using LibrarySystem.Application.Users;

namespace LibrarySystem.Web.Models.Users;

// One user as shown on the list and deactivate pages.
public class UserViewModel
{
    public string Id { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsActive { get; init; }

    // True for the Admin who is looking at the page.
    public bool IsCurrentUser { get; init; }

    public static UserViewModel From(UserSummary user, string currentUserId) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        IsActive = user.IsActive,
        IsCurrentUser = user.Id == currentUserId,
    };
}
