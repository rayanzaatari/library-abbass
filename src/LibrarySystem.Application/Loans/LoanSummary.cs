namespace LibrarySystem.Application.Loans;

public record LoanSummary(
    int Id,
    string BookTitle,
    string BorrowerName,
    string BorrowerEmail,
    DateTime BorrowedAtUtc,
    DateTime DueAtUtc,
    bool IsOverdue);
