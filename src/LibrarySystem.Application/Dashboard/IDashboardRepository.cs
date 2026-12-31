namespace LibrarySystem.Application.Dashboard;

public interface IDashboardRepository
{
    Task<DashboardSummary> GetSummaryAsync(DateTime nowUtc);
}
