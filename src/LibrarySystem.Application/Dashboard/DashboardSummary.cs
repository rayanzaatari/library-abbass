namespace LibrarySystem.Application.Dashboard;

// The four numbers on the dashboard.
public record DashboardSummary(int Books, int AvailableCopies, int ActiveLoans, int OverdueLoans);
