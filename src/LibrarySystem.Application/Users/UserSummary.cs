namespace LibrarySystem.Application.Users;

// One user as the pages need it. It has no password hash or other secret in it.
public record UserSummary(string Id, string FullName, string Email, string Role, bool IsActive);
