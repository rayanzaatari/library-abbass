namespace LibrarySystem.Application.Dashboard;

public class DashboardService(IDashboardRepository repository, TimeProvider clock) : IDashboardService
{
    public Task<DashboardSummary> GetSummaryAsync() =>
        repository.GetSummaryAsync(clock.GetUtcNow().UtcDateTime);
}
