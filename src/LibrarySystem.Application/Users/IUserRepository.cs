namespace LibrarySystem.Application.Users;

// What UserService needs from the user store. Infrastructure implements it with
// ASP.NET Core Identity, so this layer doesn't depend on Identity.
public interface IUserRepository
{
    Task<IReadOnlyList<UserSummary>> GetAllAsync();
    Task<UserSummary?> GetAsync(string id);
    Task<bool> EmailExistsAsync(string email);

    // Returns the reasons the account was refused (for example a weak password).
    // An empty list means the account was created.
    Task<IReadOnlyList<string>> AddAsync(string fullName, string email, string password, string role);

    Task SetRoleAsync(string id, string role);
    Task SetActiveAsync(string id, bool isActive);
}
