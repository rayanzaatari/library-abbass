namespace LibrarySystem.Application.Loans;

public record BorrowerLoanSummary(
    int Id,
    int BookId,
    string BookTitle,
    DateTime BorrowedAtUtc,
    DateTime DueAtUtc,
    DateTime? ReturnedAtUtc,
    bool IsOverdue);
