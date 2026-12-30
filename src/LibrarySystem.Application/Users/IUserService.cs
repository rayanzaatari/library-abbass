namespace LibrarySystem.Application.Users;

public interface IUserService
{
    Task<IReadOnlyList<UserSummary>> GetAllAsync();
    Task<UserSummary?> GetAsync(string id);

    // Returns the reasons the account was refused. An empty list means it was created.
    Task<IReadOnlyList<string>> CreateLibrarianAsync(string fullName, string email, string password);

    // These return false when the user doesn't exist.
    // currentUserId is the Admin who is making the change.
    Task<bool> ChangeRoleAsync(string id, string role, string currentUserId);
    Task<bool> DeactivateAsync(string id, string currentUserId);
    Task<bool> ActivateAsync(string id);
}
