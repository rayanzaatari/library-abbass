namespace LibrarySystem.Application.Dashboard;

public interface IDashboardService
{
    Task<DashboardSummary> GetSummaryAsync();
}
