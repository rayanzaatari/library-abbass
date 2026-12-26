using LibrarySystem.Domain.Common;


namespace LibrarySystem.Domain.Entities;

public class Loan
{
    private Loan () { }

    public Loan(int bookId, string borrowerId, DateTime nowUtc, int loanDays)
    {
        if (string.IsNullOrWhiteSpace(borrowerId)) throw new DomainException("Loan_BorrowerRequired");
        if (loanDays <= 0) throw new DomainException("Loan_DaysMustBePositive");

        BookId = bookId;
        BorrowerId = borrowerId;
        BorrowedAtUtc = nowUtc;
        DueAtUtc = nowUtc.AddDays(loanDays);
    }

    public int Id { get; private set; }
    public int BookId { get; private set; }
    public Book? Book { get; private set; }
    public string BorrowerId { get; private set; } = string.Empty;
    public DateTime BorrowedAtUtc { get; private set; }
    public DateTime DueAtUtc { get; private set; }
    public DateTime? ReturnedAtUtc { get; private set; }

    public bool IsOverdue(DateTime nowUtc) => ReturnedAtUtc is null && nowUtc > DueAtUtc;

    public void Return(DateTime nowUtc)
    {
        if (ReturnedAtUtc is not null) throw new DomainException("Loan_AlreadyReturned");
        ReturnedAtUtc = nowUtc;
    }

}