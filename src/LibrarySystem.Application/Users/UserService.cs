using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;

namespace LibrarySystem.Application.Users;

// The rules for managing users. Because Admins can't demote or deactivate
// themselves, the Admin making a change always keeps their own access.
public class UserService(IUserRepository repository) : IUserService
{
    public Task<IReadOnlyList<UserSummary>> GetAllAsync() => repository.GetAllAsync();

    public Task<UserSummary?> GetAsync(string id) => repository.GetAsync(id);

    public async Task<IReadOnlyList<string>> CreateLibrarianAsync(string fullName, string email, string password)
    {
        email = email.Trim();
        if (await repository.EmailExistsAsync(email)) throw new DomainException("User_EmailTaken");

        return await repository.AddAsync(fullName.Trim(), email, password, AppRoles.Librarian);
    }

    public async Task<bool> ChangeRoleAsync(string id, string role, string currentUserId)
    {
        if (!AppRoles.All.Contains(role)) throw new DomainException("User_RoleInvalid");
        if (id == currentUserId) throw new DomainException("User_CannotChangeOwnRole");

        var user = await repository.GetAsync(id);
        if (user is null) return false;

        if (user.Role != role) await repository.SetRoleAsync(id, role);
        return true;
    }

    public async Task<bool> DeactivateAsync(string id, string currentUserId)
    {
        if (id == currentUserId) throw new DomainException("User_CannotDeactivateSelf");

        return await SetActiveAsync(id, isActive: false);
    }

    public Task<bool> ActivateAsync(string id) => SetActiveAsync(id, isActive: true);

    private async Task<bool> SetActiveAsync(string id, bool isActive)
    {
        var user = await repository.GetAsync(id);
        if (user is null) return false;

        if (user.IsActive != isActive) await repository.SetActiveAsync(id, isActive);
        return true;
    }
}
