using LibrarySystem.Application.Users;

namespace LibrarySystem.Tests.Fakes;

public class FakeUserRepository : IUserRepository
{
    public List<UserSummary> Users { get; } = [];

    public Task<IReadOnlyList<UserSummary>> GetAllAsync() => Task.FromResult<IReadOnlyList<UserSummary>>(Users);

    public Task<UserSummary?> GetAsync(string id) => Task.FromResult(Users.SingleOrDefault(u => u.Id == id));

    // LoanService doesn't use these. If that changes, the test fails with a clear error.
    public Task<bool> EmailExistsAsync(string email) => throw new NotSupportedException();
    public Task<IReadOnlyList<string>> AddAsync(string fullName, string email, string password, string role) => throw new NotSupportedException();
    public Task SetRoleAsync(string id, string role) => throw new NotSupportedException();
    public Task SetActiveAsync(string id, bool isActive) => throw new NotSupportedException();
}
