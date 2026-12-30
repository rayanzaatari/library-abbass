using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence.Repositories;

// Reads users with EF Core and changes them through Identity's UserManager,
// which hashes passwords and checks the password rules.
public class UserRepository(LibraryDbContext context, UserManager<ApplicationUser> userManager) : IUserRepository
{
    public async Task<IReadOnlyList<UserSummary>> GetAllAsync() =>
        await ReadAsync(context.Users.OrderBy(u => u.FullName).ThenBy(u => u.Email));

    public async Task<UserSummary?> GetAsync(string id) =>
        (await ReadAsync(context.Users.Where(u => u.Id == id))).FirstOrDefault();

    public async Task<bool> EmailExistsAsync(string email) =>
        await userManager.FindByEmailAsync(email) is not null;

    public async Task<IReadOnlyList<string>> AddAsync(string fullName, string email, string password, string role)
    {
        // Creating the user and giving them a role are two saves.
        // The transaction makes them succeed or fail together.
        await using var transaction = await context.Database.BeginTransactionAsync();

        var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName };
        try
        {
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded) return result.Errors.Select(e => e.Description).ToList();
        }
        // Two people can pass the email check at the same moment.
        // The unique index then refuses the second one.
        catch (DbUpdateException ex) when (ex.IsDuplicateKey())
        {
            throw new DomainException("User_EmailTaken");
        }

        EnsureSucceeded(await userManager.AddToRoleAsync(user, role));
        await transaction.CommitAsync();
        return [];
    }

    public async Task SetRoleAsync(string id, string role)
    {
        var user = await FindAsync(id);

        await using var transaction = await context.Database.BeginTransactionAsync();
        EnsureSucceeded(await userManager.RemoveFromRolesAsync(user, await userManager.GetRolesAsync(user)));
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role));
        // A new stamp makes the cookies this user already has out of date.
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));
        await transaction.CommitAsync();
    }

    public async Task SetActiveAsync(string id, bool isActive)
    {
        var user = await FindAsync(id);

        user.IsActive = isActive;
        // Saves IsActive together with a new stamp, which signs the user out
        // everywhere the next time their cookie is checked.
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));
    }

    private async Task<ApplicationUser> FindAsync(string id) =>
        await userManager.FindByIdAsync(id)
        ?? throw new InvalidOperationException($"User {id} doesn't exist.");

    private async Task<List<UserSummary>> ReadAsync(IQueryable<ApplicationUser> users)
    {
        var rows = await users
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.IsActive,
                Roles = context.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .ToList(),
            })
            .ToListAsync();

        // AppRoles.All goes from the strongest role to the weakest, so a user who
        // somehow has two roles is shown with the strongest one.
        return rows
            .Select(u => new UserSummary(
                u.Id, u.FullName, u.Email ?? "",
                AppRoles.All.FirstOrDefault(role => u.Roles.Contains(role)) ?? "",
                u.IsActive))
            .ToList();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded) return;

        // Identity checks a version number (ConcurrencyStamp) on every save,
        // like RowVersion on Book.
        if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            throw new DomainException("User_ChangedByOther");
        }
        throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
